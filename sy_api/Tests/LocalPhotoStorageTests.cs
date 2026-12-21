using Infrastructure.Storage;

namespace Tests;

public class LocalPhotoStorageTests : IDisposable
{
    private const string AbsoluteKeyMarker = "<absolute>";

    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "sy-storage-tests", Guid.NewGuid().ToString("N"));

    private readonly LocalPhotoStorage _storage;

    public LocalPhotoStorageTests()
    {
        _storage = new LocalPhotoStorage(_root);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static async Task<byte[]> ReadAll(Stream stream)
    {
        await using (stream)
        {
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            return buffer.ToArray();
        }
    }

    [Fact]
    public async Task SaveThenOpenRead_ReturnsSameBytes()
    {
        await _storage.SaveAsync("album/a.jpg", new MemoryStream(new byte[] { 1, 2, 3 }));

        var stream = await _storage.OpenReadAsync("album/a.jpg");

        Assert.NotNull(stream);
        Assert.Equal(new byte[] { 1, 2, 3 }, await ReadAll(stream));
        Assert.True(File.Exists(Path.Combine(_root, "album", "a.jpg")));
    }

    [Fact]
    public async Task OpenRead_ReturnsNull_WhenMissing()
    {
        Assert.Null(await _storage.OpenReadAsync("album/missing.jpg"));
    }

    [Fact]
    public async Task BackslashTraversal_IsRejectedOnWindows_AndStaysInsideRootElsewhere()
    {
        const string key = "..\\escape.jpg";

        if (OperatingSystem.IsWindows())
        {
            await Assert.ThrowsAsync<ArgumentException>(
                () => _storage.SaveAsync(key, new MemoryStream(new byte[] { 9 })));
        }
        else
        {
            // On Linux/macOS a backslash is an ordinary file-name character: the file stays in the root.
            await _storage.SaveAsync(key, new MemoryStream(new byte[] { 9 }));
            Assert.True(File.Exists(Path.Combine(_root, key)));
        }

        Assert.False(File.Exists(Path.GetFullPath(Path.Combine(_root, "..", "escape.jpg"))));
    }

    [Fact]
    public async Task FailedSave_LeavesNoPartialFile()
    {
        await Assert.ThrowsAsync<IOException>(
            () => _storage.SaveAsync("album/partial.jpg", new FailingStream(bytesBeforeFailure: 4096)));

        Assert.Null(await _storage.OpenReadAsync("album/partial.jpg"));
        var albumDir = Path.Combine(_root, "album");
        Assert.True(!Directory.Exists(albumDir) || Directory.GetFiles(albumDir).Length == 0);
    }

    /// <summary>Returns some bytes, then fails like a disk-full or network error.</summary>
    private sealed class FailingStream(int bytesBeforeFailure) : Stream
    {
        private int _remaining = bytesBeforeFailure;

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_remaining <= 0) throw new IOException("simulated failure mid-write");
            var n = Math.Min(count, _remaining);
            Array.Fill(buffer, (byte)7, offset, n);
            _remaining -= n;
            return n;
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => 0; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    [Fact]
    public async Task Delete_RemovesFile_AndIgnoresMissing()
    {
        await _storage.SaveAsync("album/a.jpg", new MemoryStream(new byte[] { 1 }));

        await _storage.DeleteAsync("album/a.jpg");

        Assert.Null(await _storage.OpenReadAsync("album/a.jpg"));
        await _storage.DeleteAsync("album/a.jpg");
    }

    [Theory]
    [InlineData("../escape.jpg")]
    [InlineData("album/../../escape.jpg")]
    [InlineData(AbsoluteKeyMarker)]
    public async Task RejectsKeysOutsideRoot(string key)
    {
        if (key == AbsoluteKeyMarker)
        {
            key = Path.Combine(Path.GetTempPath(), "sy-storage-tests", $"abs-{Guid.NewGuid():N}.jpg");
        }

        var resolved = Path.GetFullPath(Path.Combine(_root, key));

        await Assert.ThrowsAsync<ArgumentException>(
            () => _storage.SaveAsync(key, new MemoryStream(new byte[] { 9 })));
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.OpenReadAsync(key));
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.DeleteAsync(key));
        Assert.False(File.Exists(resolved));
    }
}
