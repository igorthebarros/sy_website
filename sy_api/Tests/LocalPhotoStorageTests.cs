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
    public async Task Delete_RemovesFile_AndIgnoresMissing()
    {
        await _storage.SaveAsync("album/a.jpg", new MemoryStream(new byte[] { 1 }));

        await _storage.DeleteAsync("album/a.jpg");

        Assert.Null(await _storage.OpenReadAsync("album/a.jpg"));
        await _storage.DeleteAsync("album/a.jpg");
    }

    [Theory]
    [InlineData("../escape.jpg")]
    [InlineData("..\\escape.jpg")]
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
