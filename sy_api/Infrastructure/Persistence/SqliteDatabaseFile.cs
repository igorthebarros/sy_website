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

            if (string.IsNullOrWhiteSpace(dataSource) ||
                dataSource.Equals(":memory:", StringComparison.OrdinalIgnoreCase))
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
