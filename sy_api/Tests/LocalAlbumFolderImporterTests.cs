using LocalAlbumImporter.Import;
using Infrastructure.Imaging;
using Infrastructure.Persistence;
using Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;

namespace Tests;

public sealed class LocalAlbumFolderImporterTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"local-album-import-{Guid.NewGuid():N}");
    private readonly TestDatabase _database = new();

    public LocalAlbumFolderImporterTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public async Task Dry_run_does_not_write_database_or_storage()
    {
        var input = CreateInput();
        var storageRoot = Path.Combine(_directory, "storage");

        var report = await CreateImporter(storageRoot).RunAsync(input, apply: false);

        Assert.True(report.Succeeded);
        Assert.Equal("dry-run", Assert.Single(report.Albums).Status);
        Assert.Equal(2, report.PhotoCount);
        Assert.False(Directory.Exists(storageRoot));
        await using var db = _database.CreateContext();
        Assert.Empty(await db.Photoshoots.ToListAsync());
        Assert.Empty(await db.Photos.ToListAsync());
    }

    [Fact]
    public async Task Apply_creates_display_and_thumbnail_records_and_reimport_is_idempotent()
    {
        var input = CreateInput();
        var storageRoot = Path.Combine(_directory, "storage");
        var importer = CreateImporter(storageRoot);

        var first = await importer.RunAsync(input, apply: true);

        Assert.True(first.Succeeded);
        Assert.Equal("imported", Assert.Single(first.Albums).Status);
        await using (var db = _database.CreateContext())
        {
            var album = await db.Photoshoots.Include(item => item.Photos).SingleAsync();
            Assert.Equal("Album Test", album.Name);
            var photos = album.Photos.OrderBy(photo => photo.UploadedAt).ThenBy(photo => photo.Id).ToArray();
            Assert.Equal(new[] { "001.jpg", "002.png" }, photos.Select(photo => photo.OriginalFileName));
            Assert.All(photos, photo =>
            {
                Assert.StartsWith("local:", photo.TelegramFileUniqueId, StringComparison.Ordinal);
                Assert.Equal("image/jpeg", photo.ContentType);
                Assert.True(photo.SizeBytes > 0);
                Assert.NotNull(photo.Width);
                Assert.NotNull(photo.Height);
                Assert.EndsWith("_thumb.jpg", photo.ThumbnailKey, StringComparison.Ordinal);
            });

            var storage = new LocalPhotoStorage(storageRoot);
            foreach (var photo in photos)
            {
                await using var display = await storage.OpenReadAsync(photo.StorageKey);
                await using var thumbnail = await storage.OpenReadAsync(photo.ThumbnailKey!);
                Assert.NotNull(display);
                Assert.NotNull(thumbnail);
                Assert.True(display!.Length == photo.SizeBytes);
                Assert.True(thumbnail!.Length > 0);
            }
        }

        var second = await importer.RunAsync(input, apply: true);

        Assert.True(second.Succeeded);
        Assert.Equal("already-imported", Assert.Single(second.Albums).Status);
        await using var verify = _database.CreateContext();
        Assert.Equal(1, await verify.Photoshoots.CountAsync());
        Assert.Equal(2, await verify.Photos.CountAsync());
    }

    [Fact]
    public async Task Apply_imports_metadata_from_json_sidecar_without_requiring_photo_files_in_the_manifest()
    {
        var input = CreateInput();
        File.WriteAllText(
            Path.Combine(input, "album-metadata.json"),
            """
            {
              "albums": [{
                "name": "Album Test",
                "description": "Ensaio de família em Curitiba.",
                "location": "Curitiba, PR",
                "photos": [{
                  "fileName": "001.jpg",
                  "altText": "Família reunida ao ar livre.",
                  "caption": "Um encontro especial em Curitiba."
                }]
              }]
            }
            """);

        var report = await CreateImporter(Path.Combine(_directory, "storage"))
            .RunAsync(input, apply: true);

        Assert.True(report.Succeeded);
        await using var db = _database.CreateContext();
        var album = await db.Photoshoots.Include(item => item.Photos).SingleAsync();
        Assert.Equal("Ensaio de família em Curitiba.", album.Description);
        Assert.Equal("Curitiba, PR", album.Location);
        var photo = Assert.Single(album.Photos, item => item.OriginalFileName == "001.jpg");
        Assert.Equal("Família reunida ao ar livre.", photo.AltText);
        Assert.Equal("Um encontro especial em Curitiba.", photo.Caption);
    }

    [Fact]
    public async Task Invalid_sidecar_photo_reference_fails_preflight_without_writing()
    {
        var input = CreateInput();
        File.WriteAllText(
            Path.Combine(input, "album-metadata.json"),
            """
            {
              "albums": [{
                "name": "Album Test",
                "photos": [{ "fileName": "../outside.jpg", "altText": "Invalid reference" }]
              }]
            }
            """);
        var storageRoot = Path.Combine(_directory, "storage");
        var importer = CreateImporter(storageRoot);

        await Assert.ThrowsAsync<InvalidDataException>(() => importer.RunAsync(input, apply: true));

        await using var db = _database.CreateContext();
        Assert.Empty(await db.Photoshoots.ToListAsync());
        Assert.Empty(await db.Photos.ToListAsync());
        Assert.False(Directory.Exists(storageRoot));
    }

    [Fact]
    public async Task Invalid_image_rolls_back_album_without_leaving_storage_files()
    {
        var input = Path.Combine(_directory, "input");
        var albumDirectory = Path.Combine(input, "Broken Album");
        Directory.CreateDirectory(albumDirectory);
        File.WriteAllBytes(Path.Combine(albumDirectory, "broken.jpg"), [1, 2, 3, 4]);
        var storageRoot = Path.Combine(_directory, "storage");

        var report = await CreateImporter(storageRoot).RunAsync(input, apply: true);

        Assert.False(report.Succeeded);
        Assert.Equal("error", Assert.Single(report.Albums).Status);
        await using var db = _database.CreateContext();
        Assert.Empty(await db.Photoshoots.ToListAsync());
        Assert.Empty(await db.Photos.ToListAsync());
        Assert.False(Directory.Exists(storageRoot));
    }

    [Fact]
    public async Task Storage_failure_rolls_back_album_and_removes_written_display_file()
    {
        var input = CreateInput();
        var storageRoot = Path.Combine(_directory, "storage");
        var failingStorage = new FailingThumbnailStorage(new LocalPhotoStorage(storageRoot));
        var importer = new LocalAlbumFolderImporter(
            () => _database.CreateContext(),
            failingStorage,
            new SkiaPhotoProcessor());

        var report = await importer.RunAsync(input, apply: true);

        Assert.False(report.Succeeded);
        Assert.Equal("error", Assert.Single(report.Albums).Status);
        await using var db = _database.CreateContext();
        Assert.Empty(await db.Photoshoots.ToListAsync());
        Assert.Empty(await db.Photos.ToListAsync());
        Assert.Empty(Directory.GetFiles(storageRoot, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Existing_album_name_conflict_prevents_all_writes()
    {
        var input = CreateInput();
        await using (var db = _database.CreateContext())
        {
            db.Photoshoots.Add(new Photoshoot { Name = "ALBUM TEST", CreatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }

        var storageRoot = Path.Combine(_directory, "storage");
        var report = await CreateImporter(storageRoot).RunAsync(input, apply: true);

        Assert.False(report.Succeeded);
        Assert.Equal("error", Assert.Single(report.Albums).Status);
        Assert.False(Directory.Exists(storageRoot));
        await using var verify = _database.CreateContext();
        Assert.Equal(1, await verify.Photoshoots.CountAsync());
        Assert.Empty(await verify.Photos.ToListAsync());
    }

    public void Dispose()
    {
        _database.Dispose();
        Directory.Delete(_directory, recursive: true);
    }

    private LocalAlbumFolderImporter CreateImporter(string storageRoot) =>
        new(
            () => _database.CreateContext(),
            new LocalPhotoStorage(storageRoot),
            new SkiaPhotoProcessor());

    private string CreateInput()
    {
        var albumDirectory = Path.Combine(_directory, "input", "Album Test");
        Directory.CreateDirectory(albumDirectory);
        File.WriteAllBytes(Path.Combine(albumDirectory, "001.jpg"), TestImages.Jpeg(24, 16));
        File.WriteAllBytes(Path.Combine(albumDirectory, "002.png"), TestImages.Png(20, 12));
        return Path.GetDirectoryName(albumDirectory)!;
    }

    private sealed class FailingThumbnailStorage(IPhotoStorage inner) : IPhotoStorage
    {
        public Task SaveAsync(string key, Stream content, CancellationToken ct = default)
        {
            return key.EndsWith("_thumb.jpg", StringComparison.Ordinal)
                ? Task.FromException(new IOException("Synthetic thumbnail write failure."))
                : inner.SaveAsync(key, content, ct);
        }

        public Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default) =>
            inner.OpenReadAsync(key, ct);

        public Task DeleteAsync(string key, CancellationToken ct = default) =>
            inner.DeleteAsync(key, ct);
    }
}
