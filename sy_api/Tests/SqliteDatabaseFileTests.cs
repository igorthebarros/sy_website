using Infrastructure.Persistence;

namespace Tests;

public class SqliteDatabaseFileTests : IDisposable
{
    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "sy-db-folder-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void EnsureDirectory_CreatesMissingFolderOfDataSource()
    {
        var folder = Path.Combine(_root, "nested", "SyPortfolio");

        SqliteDatabaseFile.EnsureDirectory($"Data Source={Path.Combine(folder, "sy.db")}");

        Assert.True(Directory.Exists(folder));
    }

    [Theory]
    [InlineData("Data Source=:memory:")]
    [InlineData("Data Source=sy.db")]
    [InlineData("Data Source=|DataDirectory|sy.db")]
    [InlineData("Data Source=file:sy.db?cache=shared")]
    [InlineData("Data Source=file:C:/sy-data/sy.db?mode=rwc")]
    public void EnsureDirectory_IgnoresInMemoryAndBareFileNames(string connectionString)
    {
        SqliteDatabaseFile.EnsureDirectory(connectionString);
    }
}
