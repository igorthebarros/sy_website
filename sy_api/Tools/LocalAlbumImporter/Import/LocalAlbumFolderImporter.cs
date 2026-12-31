using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Infrastructure.Imaging;
using Infrastructure.Persistence;
using Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Service.Services;

namespace LocalAlbumImporter.Import;

public sealed record LocalAlbumImportResult(string AlbumName, int PhotoCount, string Status, string? Message);

public sealed record LocalFolderImportReport(
    bool Applied,
    int AlbumCount,
    int PhotoCount,
    long SourceBytes,
    IReadOnlyList<LocalAlbumImportResult> Albums)
{
    public bool Succeeded => Albums.All(album => album.Status is not ("error" or "not-applied"));
}

public sealed class LocalAlbumFolderImporter
{
    private const long MaxSourceFileBytes = 100 * 1024 * 1024;
    private const string MetadataFileName = "album-metadata.json";
    private static readonly HashSet<string> SupportedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    private static readonly char[] InvalidPortableNameCharacters = "<>:\"/\\|?*".ToCharArray();

    private readonly Func<SyDbContext> _createDbContext;
    private readonly IPhotoStorage _storage;
    private readonly IPhotoProcessor _processor;

    public LocalAlbumFolderImporter(
        Func<SyDbContext> createDbContext,
        IPhotoStorage storage,
        IPhotoProcessor processor)
    {
        _createDbContext = createDbContext;
        _storage = storage;
        _processor = processor;
    }

    public async Task<LocalFolderImportReport> RunAsync(
        string inputDirectory,
        bool apply,
        CancellationToken ct = default)
    {
        var albums = await InventoryAsync(inputDirectory, ct);
        await EnsureDatabaseReadyAsync(ct);

        var plans = new List<AlbumPlan>(albums.Count);
        foreach (var album in albums)
        {
            var existing = await InspectExistingAlbumAsync(album, ct);
            plans.Add(new AlbumPlan(album, existing.Status, existing.Message));
        }

        if (apply && plans.Any(plan => plan.Status == "error"))
        {
            return CreateReport(apply, albums, plans.Select(plan =>
                plan.Status == "ready"
                    ? plan.Result with { Status = "not-applied", Message = "Preflight found an album conflict; no albums were written." }
                    : plan.Result));
        }

        if (!apply)
        {
            return CreateReport(false, albums, plans.Select(plan =>
                plan.Status == "ready" ? plan.Result with { Status = "dry-run" } : plan.Result));
        }

        var results = new List<LocalAlbumImportResult>(plans.Count);
        foreach (var plan in plans)
        {
            if (plan.Status == "already-imported")
            {
                results.Add(plan.Result);
                continue;
            }

            try
            {
                await ImportAlbumAsync(plan.Album, ct);
                results.Add(plan.Result with { Status = "imported", Message = null });
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                results.Add(plan.Result with
                {
                    Status = "error",
                    Message = GetSafeError(exception)
                });
            }
        }

        return CreateReport(true, albums, results);
    }

    private async Task<List<AlbumInventory>> InventoryAsync(string inputDirectory, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputDirectory);
        var root = Path.GetFullPath(inputDirectory);
        if (!Directory.Exists(root))
        {
            throw new DirectoryNotFoundException("The input directory does not exist.");
        }

        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
        {
            throw new InvalidDataException("The input directory cannot be a symbolic link.");
        }

        var directories = Directory.EnumerateDirectories(root, "*", SearchOption.TopDirectoryOnly)
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(Path.GetFileName, StringComparer.Ordinal)
            .ToArray();
        if (directories.Length == 0)
        {
            throw new InvalidDataException("The input directory contains no album subdirectories.");
        }

        var metadata = await ReadMetadataAsync(root, directories, ct);
        var albums = new List<AlbumInventory>(directories.Length);
        var normalizedNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (var directory in directories)
        {
            ct.ThrowIfCancellationRequested();
            if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException("Album directories cannot be symbolic links.");
            }

            if (Directory.EnumerateDirectories(directory, "*", SearchOption.TopDirectoryOnly).Any())
            {
                throw new InvalidDataException("Nested directories are not supported inside an album.");
            }

            var albumName = Path.GetFileName(directory);
            ValidateAlbumName(albumName);
            var normalizedName = Photoshoot.NormalizeKey(albumName);
            if (!normalizedNames.Add(normalizedName))
            {
                throw new InvalidDataException("Two source directories normalize to the same album name.");
            }

            metadata.TryGetValue(normalizedName, out var albumMetadata);
            var photoMetadata = albumMetadata?.Photos.ToDictionary(
                photo => photo.FileName,
                StringComparer.Ordinal);
            var filePaths = Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly)
                .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(Path.GetFileName, StringComparer.Ordinal)
                .ToArray();
            if (filePaths.Length == 0)
            {
                throw new InvalidDataException($"Album '{albumName}' contains no images.");
            }

            var photos = new List<PhotoInventory>(filePaths.Length);
            foreach (var filePath in filePaths)
            {
                ct.ThrowIfCancellationRequested();
                if ((File.GetAttributes(filePath) & FileAttributes.ReparsePoint) != 0)
                {
                    throw new InvalidDataException("Photo files cannot be symbolic links.");
                }

                var extension = Path.GetExtension(filePath);
                if (!SupportedExtensions.Contains(extension))
                {
                    throw new InvalidDataException($"Album '{albumName}' contains an unsupported file type.");
                }

                var file = new FileInfo(filePath);
                if (file.Length <= 0 || file.Length > MaxSourceFileBytes)
                {
                    throw new InvalidDataException($"Album '{albumName}' contains a file outside the 1..104857600 byte limit.");
                }

                if (file.Name.Length > 255)
                {
                    throw new InvalidDataException($"Album '{albumName}' contains a filename longer than 255 characters.");
                }

                string fileHash;
                await using (var stream = new FileStream(
                    file.FullName,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    81920,
                    useAsync: true))
                {
                    using var sha = SHA256.Create();
                    fileHash = Convert.ToHexString(await sha.ComputeHashAsync(stream, ct)).ToLowerInvariant();
                }

                var contentId = CreateContentId(normalizedName, file.Name, fileHash);
                LocalPhotoMetadata? photoSeo = null;
                photoMetadata?.TryGetValue(file.Name, out photoSeo);
                photos.Add(new PhotoInventory(
                    file.FullName,
                    file.Name,
                    file.Length,
                    fileHash,
                    contentId,
                    photoSeo?.AltText,
                    photoSeo?.Caption));
            }

            albums.Add(new AlbumInventory(
                albumName,
                normalizedName,
                albumMetadata?.Description,
                albumMetadata?.Location,
                photos));
        }

        if (albums.Count == 0)
        {
            throw new InvalidDataException("The input directory contains no importable albums.");
        }

        return albums;
    }

    private static async Task<Dictionary<string, LocalAlbumMetadata>> ReadMetadataAsync(
        string root,
        IReadOnlyCollection<string> directories,
        CancellationToken ct)
    {
        var metadataPath = Path.Combine(root, MetadataFileName);
        var rootFiles = Directory.EnumerateFiles(root, "*", SearchOption.TopDirectoryOnly).ToArray();
        if (rootFiles.Any(path => !string.Equals(path, metadataPath, StringComparison.Ordinal)))
        {
            throw new InvalidDataException(
                $"The input root may contain only album directories and '{MetadataFileName}'.");
        }

        if (!File.Exists(metadataPath))
        {
            return new Dictionary<string, LocalAlbumMetadata>(StringComparer.Ordinal);
        }

        if ((File.GetAttributes(metadataPath) & FileAttributes.ReparsePoint) != 0)
        {
            throw new InvalidDataException("The album metadata file cannot be a symbolic link.");
        }

        if (new FileInfo(metadataPath).Length > 2 * 1024 * 1024)
        {
            throw new InvalidDataException("The album metadata file exceeds the 2 MiB limit.");
        }

        LocalAlbumMetadataDocument document;
        try
        {
            await using var stream = new FileStream(
                metadataPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                81920,
                useAsync: true);
            document = await JsonSerializer.DeserializeAsync<LocalAlbumMetadataDocument>(
                stream,
                new JsonSerializerOptions(JsonSerializerDefaults.Web)
                {
                    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
                },
                ct) ?? throw new InvalidDataException("The album metadata file is empty.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The album metadata file is not valid JSON.", exception);
        }

        var directoriesByName = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var directory in directories)
        {
            if (!directoriesByName.TryAdd(
                Photoshoot.NormalizeKey(Path.GetFileName(directory)),
                directory))
            {
                throw new InvalidDataException("Two source directories normalize to the same album name.");
            }
        }

        var metadataByAlbum = new Dictionary<string, LocalAlbumMetadata>(StringComparer.Ordinal);

        if (document.Albums is null)
        {
            throw new InvalidDataException("The album metadata file must contain an albums array.");
        }

        foreach (var album in document.Albums)
        {
            if (album is null || string.IsNullOrWhiteSpace(album.Name) || album.Photos is null)
            {
                throw new InvalidDataException("The album metadata file contains an incomplete album entry.");
            }

            var normalizedName = Photoshoot.NormalizeKey(album.Name);
            if (!directoriesByName.TryGetValue(normalizedName, out var albumDirectory))
            {
                throw new InvalidDataException($"Metadata references an unknown album '{album.Name}'.");
            }

            if (!metadataByAlbum.TryAdd(normalizedName, album))
            {
                throw new InvalidDataException("The album metadata file contains duplicate album entries.");
            }

            ValidateOptionalText(album.Description, 1000, "description");
            ValidateOptionalText(album.Location, 100, "location");

            var sourceFileNames = Directory.EnumerateFiles(albumDirectory, "*", SearchOption.TopDirectoryOnly)
                .Select(Path.GetFileName)
                .ToHashSet(StringComparer.Ordinal);
            var photoFileNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var photo in album.Photos)
            {
                if (photo is null
                    || string.IsNullOrWhiteSpace(photo.FileName)
                    || !string.Equals(Path.GetFileName(photo.FileName), photo.FileName, StringComparison.Ordinal)
                    || !sourceFileNames.Contains(photo.FileName)
                    || !photoFileNames.Add(photo.FileName))
                {
                    throw new InvalidDataException(
                        $"Metadata in album '{album.Name}' references an invalid or duplicate photo filename.");
                }

                ValidateOptionalText(photo.AltText, 500, "altText");
                ValidateOptionalText(photo.Caption, 1024, "caption");
            }
        }

        return metadataByAlbum;
    }

    private static void ValidateOptionalText(string? value, int maxLength, string fieldName)
    {
        if (value is not null && (string.IsNullOrWhiteSpace(value) || value.Length > maxLength))
        {
            throw new InvalidDataException(
                $"Metadata field '{fieldName}' must be non-empty and no longer than {maxLength} characters.");
        }
    }

    private static void ValidateAlbumName(string albumName)
    {
        if (string.IsNullOrWhiteSpace(albumName)
            || albumName.Length > 100
            || albumName != albumName.Trim()
            || Photoshoot.NormalizeKey(AlbumNames.Sanitize(albumName)) == Photoshoot.NormalizeKey(AlbumNames.Default)
            || !string.Equals(AlbumNames.Sanitize(albumName), albumName, StringComparison.Ordinal)
            || albumName.Any(character =>
                char.IsControl(character) || InvalidPortableNameCharacters.Contains(character)))
        {
            throw new InvalidDataException("An album directory name is not a safe public album name.");
        }
    }

    private async Task EnsureDatabaseReadyAsync(CancellationToken ct)
    {
        await using var db = _createDbContext();
        var pending = await db.Database.GetPendingMigrationsAsync(ct);
        if (pending.Any())
        {
            throw new InvalidOperationException("The target database has pending migrations; prepare the staging database first.");
        }
    }

    private async Task<(string Status, string? Message)> InspectExistingAlbumAsync(
        AlbumInventory album,
        CancellationToken ct)
    {
        await using var db = _createDbContext();
        var existing = await db.Photoshoots
            .AsNoTracking()
            .Include(candidate => candidate.Photos)
            .SingleOrDefaultAsync(candidate => candidate.NormalizedName == album.NormalizedName, ct);
        if (existing is null)
        {
            return ("ready", null);
        }

        var expectedIds = album.Photos.Select(photo => CreateLegacyUniqueId(photo.ContentId)).ToHashSet(StringComparer.Ordinal);
        if (existing.Photos.Count != expectedIds.Count
            || !existing.Photos.Select(photo => photo.TelegramFileUniqueId).ToHashSet(StringComparer.Ordinal).SetEquals(expectedIds))
        {
            return ("error", "An album with this name already exists with different or partial contents.");
        }

        foreach (var photo in existing.Photos)
        {
            if (photo.ThumbnailKey is null)
            {
                return ("error", "The existing imported album is missing a thumbnail key.");
            }

            await using var display = await _storage.OpenReadAsync(photo.StorageKey, ct);
            await using var thumbnail = await _storage.OpenReadAsync(photo.ThumbnailKey, ct);
            if (display is null || thumbnail is null || display.Length != photo.SizeBytes || thumbnail.Length <= 0)
            {
                return ("error", "The existing imported album has missing or invalid stored files.");
            }
        }

        return ("already-imported", "All photo records and stored variants already exist.");
    }

    private async Task ImportAlbumAsync(AlbumInventory source, CancellationToken ct)
    {
        await using var db = _createDbContext();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var createdKeys = new List<string>();

        try
        {
            var exists = await db.Photoshoots.AnyAsync(
                album => album.NormalizedName == source.NormalizedName,
                ct);
            if (exists)
            {
                throw new InvalidOperationException("Album state changed after preflight; refusing to merge.");
            }

            var importedAt = DateTime.UtcNow;
            var album = new Photoshoot
            {
                Name = source.Name,
                Description = source.Description,
                Location = source.Location,
                CreatedAt = importedAt
            };
            db.Photoshoots.Add(album);
            await db.SaveChangesAsync(ct);

            for (var index = 0; index < source.Photos.Count; index++)
            {
                ct.ThrowIfCancellationRequested();
                var photoSource = source.Photos[index];
                var original = await File.ReadAllBytesAsync(photoSource.FullPath, ct);
                if (original.LongLength != photoSource.SizeBytes
                    || !Convert.ToHexString(SHA256.HashData(original))
                        .Equals(photoSource.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("A source image changed after preflight.");
                }

                var processed = _processor.Process(original);
                var baseName = $"{source.Name}/{photoSource.ContentId}";
                var storageKey = $"{baseName}.jpg";
                var thumbnailKey = $"{baseName}_thumb.jpg";
                await EnsureStorageKeyAvailableAsync(storageKey, ct);
                await EnsureStorageKeyAvailableAsync(thumbnailKey, ct);

                // These IDs are namespaced local-import keys in the legacy Telegram ID column.
                createdKeys.Add(storageKey);
                await using (var display = new MemoryStream(processed.Display, writable: false))
                {
                    await _storage.SaveAsync(storageKey, display, ct);
                }

                createdKeys.Add(thumbnailKey);
                await using (var thumbnail = new MemoryStream(processed.Thumbnail, writable: false))
                {
                    await _storage.SaveAsync(thumbnailKey, thumbnail, ct);
                }

                await EnsureStoredBytesMatchAsync(storageKey, processed.Display, ct);
                await EnsureStoredBytesMatchAsync(thumbnailKey, processed.Thumbnail, ct);

                db.Photos.Add(new Photo
                {
                    PhotoshootId = album.Id,
                    StorageKey = storageKey,
                    ThumbnailKey = thumbnailKey,
                    Width = processed.Width,
                    Height = processed.Height,
                    OriginalFileName = photoSource.FileName,
                    ContentType = "image/jpeg",
                    SizeBytes = processed.Display.LongLength,
                    UploadedAt = importedAt.AddTicks(index),
                    TelegramFileUniqueId = CreateLegacyUniqueId(photoSource.ContentId),
                    AltText = photoSource.AltText,
                    Caption = photoSource.Caption
                });
            }

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (Exception importError)
        {
            var cleanupErrors = new List<Exception>();
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch (Exception rollbackError)
            {
                cleanupErrors.Add(rollbackError);
            }

            db.ChangeTracker.Clear();
            foreach (var key in createdKeys)
            {
                try
                {
                    await _storage.DeleteAsync(key, CancellationToken.None);
                }
                catch (Exception cleanupError)
                {
                    cleanupErrors.Add(cleanupError);
                }
            }

            if (cleanupErrors.Count > 0)
            {
                throw new AggregateException("Album import failed and rollback cleanup was incomplete.",
                    [importError, .. cleanupErrors]);
            }

            throw;
        }
    }

    private async Task EnsureStorageKeyAvailableAsync(string key, CancellationToken ct)
    {
        await using var existing = await _storage.OpenReadAsync(key, ct);
        if (existing is not null)
        {
            throw new InvalidOperationException("A generated storage key already exists; refusing to overwrite it.");
        }
    }

    private async Task EnsureStoredBytesMatchAsync(string key, byte[] expected, CancellationToken ct)
    {
        await using var stored = await _storage.OpenReadAsync(key, ct)
            ?? throw new InvalidDataException("A generated image variant is missing from storage.");
        await using var buffer = new MemoryStream();
        await stored.CopyToAsync(buffer, ct);
        if (!buffer.ToArray().AsSpan().SequenceEqual(expected))
        {
            throw new InvalidDataException("A generated image variant differs from the processed output.");
        }
    }

    private static string CreateContentId(string normalizedAlbumName, string fileName, string fileHash)
    {
        var input = Encoding.UTF8.GetBytes($"{normalizedAlbumName}|{fileName}|{fileHash}");
        return Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();
    }

    private static string CreateLegacyUniqueId(string contentId) => $"local:{contentId}";

    private static string GetSafeError(Exception exception)
    {
        return exception is PhotoProcessingException or InvalidDataException
            ? exception.Message
            : $"Import failed ({exception.GetType().Name}).";
    }

    private static LocalFolderImportReport CreateReport(
        bool applied,
        IReadOnlyCollection<AlbumInventory> albums,
        IEnumerable<LocalAlbumImportResult> results)
    {
        return new LocalFolderImportReport(
            applied,
            albums.Count,
            albums.Sum(album => album.Photos.Count),
            albums.SelectMany(album => album.Photos).Sum(photo => photo.SizeBytes),
            results.ToArray());
    }

    private sealed record PhotoInventory(
        string FullPath,
        string FileName,
        long SizeBytes,
        string Sha256,
        string ContentId,
        string? AltText,
        string? Caption);

    private sealed record AlbumInventory(
        string Name,
        string NormalizedName,
        string? Description,
        string? Location,
        IReadOnlyList<PhotoInventory> Photos);

    private sealed record AlbumPlan(AlbumInventory Album, string Status, string? Message)
    {
        public LocalAlbumImportResult Result => new(Album.Name, Album.Photos.Count, Status, Message);
    }
}
