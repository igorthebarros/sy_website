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

            // Write to a temporary file and move it into place, so a failure half-way
            // (disk full, cancelled request) never leaves a truncated image under the key.
            var tempPath = $"{fullPath}.{Guid.NewGuid():N}.tmp";
            try
            {
                await using (var file = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    await content.CopyToAsync(file, ct);
                }

                File.Move(tempPath, fullPath, overwrite: true);
            }
            catch
            {
                TryDeleteTemp(tempPath);
                throw;
            }
        }

        public Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default)
        {
            var fullPath = ResolvePath(key);

            // Open directly instead of checking File.Exists first: the file may be removed
            // between the check and the open, which must still mean "missing", not an error.
            try
            {
                Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
                return Task.FromResult<Stream?>(stream);
            }
            catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
            {
                return Task.FromResult<Stream?>(null);
            }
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

        private static void TryDeleteTemp(string tempPath)
        {
            try
            {
                File.Delete(tempPath);
            }
            catch (IOException)
            {
                // Best effort: a stray .tmp file is never served (keys never end in .tmp).
            }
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
