using Microsoft.Data.Sqlite;

namespace Infrastructure.Persistence
{
    public static class SqliteDatabaseFile
    {
        /// <summary>
        /// SQLite creates the database file but not its folder; create the folder of the
        /// connection string's data source so the first startup on a new machine works.
        /// </summary>
        public static void EnsureDirectory(string connectionString)
        {
            var dataSource = new SqliteConnectionStringBuilder(connectionString).DataSource;

            // In-memory databases, URI file names ("file:...") and |DataDirectory| placeholders are not
            // plain paths; SQLite resolves them itself, so leave their folders alone.
            if (string.IsNullOrWhiteSpace(dataSource) ||
                dataSource.Equals(":memory:", StringComparison.OrdinalIgnoreCase) ||
                dataSource.StartsWith("file:", StringComparison.OrdinalIgnoreCase) ||
                dataSource.Contains("|DataDirectory|", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var directory = Path.GetDirectoryName(Path.GetFullPath(dataSource));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }
    }
}
