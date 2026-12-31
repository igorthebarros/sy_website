using API.Controllers;
using Infrastructure.Storage;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Service.Services;

namespace Tests;

/// <summary>
/// A visitor who leaves the page cancels in-flight requests. That is not a server error:
/// it must not be logged as one, nor answered with a 500.
/// </summary>
public class CancelledRequestTests
{
    private static CancellationToken Cancelled()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        return source.Token;
    }

    public static TheoryData<string> Endpoints => new() { "albums", "album-photos", "photo-content", "photo-thumbnail" };

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task CancelledRequest_IsNotLoggedAsErrorNorAnswered500(string endpoint)
    {
        var albumsLog = new RecordingLogger<AlbumsController>();
        var photosLog = new RecordingLogger<PhotosController>();
        var albums = new AlbumsController(new CancellingQueryService(), albumsLog)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
        var photos = new PhotosController(new CancellingQueryService(), new LocalPhotoStorage(Path.GetTempPath()), photosLog)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
        var ct = Cancelled();

        IActionResult result = endpoint switch
        {
            "albums" => await albums.GetAlbums(ct),
            "album-photos" => await albums.GetAlbumPhotos(1, ct),
            "photo-content" => await photos.GetPhotoContent(1, ct),
            _ => await photos.GetPhotoThumbnail(1, ct),
        };

        var status = Assert.IsType<StatusCodeResult>(result);
        Assert.Equal(499, status.StatusCode);
        Assert.DoesNotContain(albumsLog.Levels.Concat(photosLog.Levels), level => level >= LogLevel.Error);
    }

    private sealed class CancellingQueryService : IAlbumQueryService
    {
        public Task<IReadOnlyList<AlbumSummary>> GetPublicAlbumsAsync(CancellationToken ct = default) =>
            throw new OperationCanceledException(ct);

        public Task<IReadOnlyList<PhotoSummary>?> GetPublicAlbumPhotosAsync(int albumId, CancellationToken ct = default) =>
            throw new OperationCanceledException(ct);

        public Task<IReadOnlyList<AlbumImageSitemapEntry>> GetPublicAlbumImageSitemapAsync(CancellationToken ct = default) =>
            throw new OperationCanceledException(ct);

        public Task<PhotoFile?> GetPublicPhotoFileAsync(int photoId, CancellationToken ct = default) =>
            throw new OperationCanceledException(ct);

        public Task<PhotoFile?> GetPublicPhotoThumbnailFileAsync(int photoId, CancellationToken ct = default) =>
            throw new OperationCanceledException(ct);
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<LogLevel> Levels { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Levels.Add(logLevel);
    }
}
