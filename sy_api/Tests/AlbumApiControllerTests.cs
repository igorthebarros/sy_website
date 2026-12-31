using System.Text.Json;
using API.Controllers;
using Infrastructure.Storage;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Service.Services;

namespace Tests;

public class AlbumApiControllerTests : IDisposable
{
    private const string AlbumDisplayName = "Pexels";

    private readonly SeededAlbums _seed = new(olderName: AlbumDisplayName);

    private readonly string _storageRoot =
        Path.Combine(Path.GetTempPath(), "sy-api-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        _seed.Dispose();

        if (Directory.Exists(_storageRoot))
        {
            Directory.Delete(_storageRoot, recursive: true);
        }
    }

    private AlbumsController NewAlbumsController() =>
        new(new AlbumQueryService(_seed.Db.CreateContext()), NullLogger<AlbumsController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };

    private (PhotosController Controller, HttpContext Http) NewPhotosController()
    {
        var http = new DefaultHttpContext();
        var controller = new PhotosController(
            new AlbumQueryService(_seed.Db.CreateContext()),
            new LocalPhotoStorage(_storageRoot),
            NullLogger<PhotosController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };
        return (controller, http);
    }

    [Fact]
    public async Task GetAlbums_ReturnsPublicAlbumNames()
    {
        var result = Assert.IsType<OkObjectResult>(await NewAlbumsController().GetAlbums(CancellationToken.None));

        var json = JsonSerializer.Serialize(result.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("\"coverPhotoUrl\":\"/api/photos/", json);
        Assert.Contains($"\"name\":\"{AlbumDisplayName}\"", json);
        Assert.Contains("\"name\":\"newer\"", json);
        Assert.DoesNotContain("\"name\":\"default\"", json);
        Assert.DoesNotContain("\"name\":\"empty\"", json);
        Assert.DoesNotContain("older/", json);
    }

    [Fact]
    public async Task GetAlbumMetadata_SetsShortPublicCacheHeader()
    {
        var albumsController = NewAlbumsController();
        var photosController = NewAlbumsController();

        Assert.IsType<OkObjectResult>(await albumsController.GetAlbums(CancellationToken.None));
        Assert.IsType<OkObjectResult>(
            await photosController.GetAlbumPhotos(_seed.Older.Id, CancellationToken.None));

        Assert.Equal("public, max-age=30", albumsController.Response.Headers.CacheControl.ToString());
        Assert.Equal("public, max-age=30", photosController.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task GetAlbums_SerializesTimestampsAsUtc()
    {
        var albumsResult = Assert.IsType<OkObjectResult>(await NewAlbumsController().GetAlbums(CancellationToken.None));
        var photosResult = Assert.IsType<OkObjectResult>(
            await NewAlbumsController().GetAlbumPhotos(_seed.Older.Id, CancellationToken.None));
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        using var albums = JsonDocument.Parse(JsonSerializer.Serialize(albumsResult.Value, options));
        using var photos = JsonDocument.Parse(JsonSerializer.Serialize(photosResult.Value, options));

        Assert.All(albums.RootElement.EnumerateArray(),
            a => Assert.EndsWith("Z", a.GetProperty("createdAt").GetString()));
        Assert.All(photos.RootElement.EnumerateArray(),
            p => Assert.EndsWith("Z", p.GetProperty("uploadedAt").GetString()));
    }

    [Fact]
    public async Task GetAlbumPhotos_ReturnsUrlsForPublicAlbum()
    {
        var result = Assert.IsType<OkObjectResult>(
            await NewAlbumsController().GetAlbumPhotos(_seed.Older.Id, CancellationToken.None));

        var json = JsonSerializer.Serialize(result.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains($"\"url\":\"/api/photos/{_seed.OlderFirst.Id}/content\"", json);
        Assert.DoesNotContain(AlbumDisplayName, json);
    }

    [Fact]
    public async Task GetAlbumPhotos_Returns404ForHiddenAlbum()
    {
        var controller = NewAlbumsController();

        Assert.IsType<NotFoundResult>(await controller.GetAlbumPhotos(_seed.Default.Id, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.GetAlbumPhotos(_seed.Empty.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetPhotoContent_StreamsFileWithTypeAndCacheHeader()
    {
        await new LocalPhotoStorage(_storageRoot).SaveAsync("older/2.png", new MemoryStream(new byte[] { 7, 8 }));
        var (controller, http) = NewPhotosController();

        var result = Assert.IsType<FileStreamResult>(
            await controller.GetPhotoContent(_seed.OlderSecond.Id, CancellationToken.None));

        Assert.Equal("image/png", result.ContentType);
        Assert.Equal("public, max-age=31536000, immutable", http.Response.Headers.CacheControl.ToString());
        await result.FileStream.DisposeAsync();
    }

    [Fact]
    public async Task GetPhotoContent_Returns404WhenFileMissingOnDisk()
    {
        var (controller, _) = NewPhotosController();

        Assert.IsType<NotFoundResult>(await controller.GetPhotoContent(_seed.OlderFirst.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetPhotoContent_Returns404ForPhotoInDefaultAlbum()
    {
        await new LocalPhotoStorage(_storageRoot).SaveAsync("default/d.jpg", new MemoryStream(new byte[] { 1 }));
        var (controller, _) = NewPhotosController();

        Assert.IsType<NotFoundResult>(await controller.GetPhotoContent(_seed.DefaultPhoto.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetAlbums_CoverUrlPointsToDisplayImage()
    {
        var result = Assert.IsType<OkObjectResult>(await NewAlbumsController().GetAlbums(CancellationToken.None));

        var json = JsonSerializer.Serialize(result.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains($"\"coverPhotoUrl\":\"/api/photos/{_seed.OlderFirst.Id}/content\"", json);
    }

    [Fact]
    public async Task GetAlbumPhotos_IncludesThumbnailUrlAndDimensions()
    {
        var result = Assert.IsType<OkObjectResult>(
            await NewAlbumsController().GetAlbumPhotos(_seed.Older.Id, CancellationToken.None));

        var json = JsonSerializer.Serialize(result.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains($"\"thumbnailUrl\":\"/api/photos/{_seed.OlderFirst.Id}/thumbnail\"", json);
        Assert.Contains("\"width\":2048", json);
        Assert.Contains("\"height\":1365", json);
        Assert.Contains("\"width\":null", json);
    }

    [Fact]
    public async Task GetPhotoThumbnail_StreamsThumbnailWithCacheHeader()
    {
        await new LocalPhotoStorage(_storageRoot).SaveAsync("older/1_thumb.jpg", new MemoryStream(new byte[] { 1, 2 }));
        var (controller, http) = NewPhotosController();

        var result = Assert.IsType<FileStreamResult>(
            await controller.GetPhotoThumbnail(_seed.OlderFirst.Id, CancellationToken.None));

        Assert.Equal("image/jpeg", result.ContentType);
        Assert.Equal("public, max-age=31536000, immutable", http.Response.Headers.CacheControl.ToString());
        await result.FileStream.DisposeAsync();
    }

    [Fact]
    public async Task GetPhotoThumbnail_Returns404WhenFileMissing()
    {
        var (controller, _) = NewPhotosController();

        Assert.IsType<NotFoundResult>(await controller.GetPhotoThumbnail(_seed.OlderFirst.Id, CancellationToken.None));
    }
}
