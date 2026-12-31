using System.Text.Json;
using System.Text.Json.Serialization;
using LocalAlbumImporter.Import;
using Infrastructure.Imaging;
using Infrastructure.Persistence;
using Infrastructure.Storage;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

if (args.Length == 0)
{
    return PrintUsage();
}

return args[0] == "import-folder"
    ? await ImportFolderAsync(args[1..])
    : PrintUsage();

static async Task<int> ImportFolderAsync(string[] args)
{
    if (!TryParseFolderArguments(args, out var options))
    {
        return PrintUsage();
    }

    try
    {
        var inputPath = Path.GetFullPath(options.InputDirectory!);
        var databasePath = Path.GetFullPath(options.DatabasePath!);
        var storagePath = Path.GetFullPath(options.StorageRoot!);
        if (!File.Exists(databasePath))
        {
            Console.Error.WriteLine("The target database file must already exist.");
            return 1;
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = options.Apply ? SqliteOpenMode.ReadWrite : SqliteOpenMode.ReadOnly
        }.ToString();
        var dbOptions = new DbContextOptionsBuilder<SyDbContext>()
            .UseSqlite(connectionString)
            .Options;

        SyDbContext CreateDbContext() => new(dbOptions);

        var importer = new LocalAlbumFolderImporter(
            CreateDbContext,
            new LocalPhotoStorage(storagePath),
            new SkiaPhotoProcessor());
        var report = await importer.RunAsync(inputPath, options.Apply);
        Console.WriteLine(JsonSerializer.Serialize(report, CreateJsonOutputOptions()));
        return report.Succeeded ? 0 : 1;
    }
    catch (InvalidDataException exception)
    {
        Console.Error.WriteLine(exception.Message);
        return 1;
    }
    catch (InvalidOperationException exception)
    {
        Console.Error.WriteLine(exception.Message);
        return 1;
    }
    catch (Exception exception) when (exception is IOException
        or UnauthorizedAccessException
        or ArgumentException
        or SqliteException)
    {
        Console.Error.WriteLine($"Folder import failed ({exception.GetType().Name}).");
        return 1;
    }
}

static bool TryParseFolderArguments(string[] args, out FolderArguments options)
{
    options = new FolderArguments();
    string? mode = null;
    var values = new Dictionary<string, string>(StringComparer.Ordinal);

    for (var index = 0; index < args.Length; index++)
    {
        var argument = args[index];
        if (argument is "--dry-run" or "--apply")
        {
            if (mode is not null)
            {
                return false;
            }

            mode = argument;
            continue;
        }

        if (argument is not ("--input" or "--db" or "--storage-root")
            || index + 1 >= args.Length
            || args[index + 1].StartsWith("--", StringComparison.Ordinal)
            || !values.TryAdd(argument, args[++index]))
        {
            return false;
        }
    }

    if (values.Count != 3
        || !values.TryGetValue("--input", out var input)
        || !values.TryGetValue("--db", out var database)
        || !values.TryGetValue("--storage-root", out var storageRoot))
    {
        return false;
    }

    options = new FolderArguments(input, database, storageRoot, mode == "--apply");
    return true;
}

static int PrintUsage()
{
    Console.Error.WriteLine("Usage:");
    Console.Error.WriteLine("  LocalAlbumImporter import-folder --input <path> --db <staging-db> --storage-root <staging-photos> [--dry-run|--apply]");
    return 2;
}

static JsonSerializerOptions CreateJsonOutputOptions() => new(JsonSerializerDefaults.Web)
{
    WriteIndented = true
};

sealed record FolderArguments(
    string? InputDirectory = null,
    string? DatabasePath = null,
    string? StorageRoot = null,
    bool Apply = false);
