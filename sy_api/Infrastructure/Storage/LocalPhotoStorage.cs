namespace Infrastructure.Storage
{
    public class LocalPhotoStorage : IPhotoStorage
    {
        private static readonly StringComparison PathComparison =
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        private readonly string _rootWithSeparator;

        public LocalPhotoStorage(string rootPath)
        {
            if (string.IsNullOrWhiteSpace(rootPath))
            {
                throw new ArgumentException("Storage root path is required.", nameof(rootPath));
            }

            _rootWithSeparator = Path.TrimEndingDirectorySeparator(Path.GetFullPath(rootPath))
                + Path.DirectorySeparatorChar;
        }

        public async Task SaveAsync(string key, Stream content, CancellationToken ct = default)
        {
            var fullPath = ResolvePath(key);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

            await using var file = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
            await content.CopyToAsync(file, ct);
        }

        public Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default)
        {
            var fullPath = ResolvePath(key);

            Stream? stream = File.Exists(fullPath)
                ? new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
                : null;

            return Task.FromResult(stream);
        }

        public Task DeleteAsync(string key, CancellationToken ct = default)
        {
            var fullPath = ResolvePath(key);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            return Task.CompletedTask;
        }

        private string ResolvePath(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Storage key is required.", nameof(key));
            }

            var fullPath = Path.GetFullPath(Path.Combine(_rootWithSeparator, key));

            if (!fullPath.StartsWith(_rootWithSeparator, PathComparison))
            {
                throw new ArgumentException($"Storage key resolves outside the storage root.", nameof(key));
            }

            return fullPath;
        }
    }
}
