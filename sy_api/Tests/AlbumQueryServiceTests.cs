using Infrastructure.Persistence;
using Service.Services;

namespace Tests;

/// <summary>Seeds four albums: default (1 photo), empty (0), older (2, yesterday), newer (1, today).</summary>
public sealed class SeededAlbums : IDisposable
{
    public TestDatabase Db { get; } = new();
    public Photoshoot Default { get; }
    public Photoshoot Empty { get; }
    public Photoshoot Older { get; }
    public Photoshoot Newer { get; }
    public Photo DefaultPhoto { get; }
    public Photo OlderFirst { get; }
    public Photo OlderSecond { get; }
    public Photo NewerPhoto { get; }

    public SeededAlbums(string olderName = "older")
    {
        var now = DateTime.UtcNow;
        using var context = Db.CreateContext();

        Default = new Photoshoot { Name = AlbumNames.Default, CreatedAt = now.AddDays(-2) };
        Empty = new Photoshoot { Name = "empty", CreatedAt = now.AddHours(-1) };
        Older = new Photoshoot { Name = olderName, CreatedAt = now.AddDays(-1) };
        Newer = new Photoshoot { Name = "newer", CreatedAt = now };

        DefaultPhoto = NewPhoto(Default, "default/d.jpg", now.AddDays(-2));
        OlderSecond = NewPhoto(Older, "older/2.png", now.AddHours(-20), "image/png");
        OlderFirst = NewPhoto(Older, "older/1.jpg", now.AddHours(-23));
        OlderFirst.ThumbnailKey = "older/1_thumb.jpg";
        OlderFirst.Width = 2048;
        OlderFirst.Height = 1365;
        NewerPhoto = NewPhoto(Newer, "newer/1.jpg", now);

        context.Photoshoots.AddRange(Default, Empty, Older, Newer);
        context.Photos.AddRange(DefaultPhoto, OlderSecond, OlderFirst, NewerPhoto);
        context.SaveChanges();
    }

    private static Photo NewPhoto(Photoshoot album, string key, DateTime uploadedAt, string contentType = "image/jpeg") => new()
    {
        Photoshoot = album,
        StorageKey = key,
        ContentType = contentType,
        SizeBytes = 3,
        UploadedAt = uploadedAt,
        TelegramFileUniqueId = "u-" + key,
    };

    public void Dispose() => Db.Dispose();
}

public class AlbumQueryServiceTests : IDisposable
{
    private readonly SeededAlbums _seed = new();

    public void Dispose() => _seed.Dispose();

    private AlbumQueryService NewService() => new(_seed.Db.CreateContext());

    [Fact]
    public async Task GetPublicAlbums_ExcludesDefaultAndEmpty_NewestFirst()
    {
        var albums = await NewService().GetPublicAlbumsAsync();

        Assert.Equal(new[] { _seed.Newer.Id, _seed.Older.Id }, albums.Select(a => a.Id));
        var older = albums.Single(a => a.Id == _seed.Older.Id);
        Assert.Equal(_seed.Older.Name, older.Name);
        Assert.Equal(2, older.PhotoCount);
        Assert.Equal(_seed.OlderFirst.Id, older.CoverPhotoId);
    }

    [Fact]
    public async Task GetPublicAlbumPhotos_OrdersByUploadTime()
    {
        var photos = await NewService().GetPublicAlbumPhotosAsync(_seed.Older.Id);

        Assert.NotNull(photos);
        Assert.Equal(new[] { _seed.OlderFirst.Id, _seed.OlderSecond.Id }, photos.Select(p => p.Id));
    }

    [Fact]
    public async Task GetPublicAlbumPhotos_ReturnsNullForHiddenOrMissingAlbums()
    {
        var service = NewService();

        Assert.Null(await service.GetPublicAlbumPhotosAsync(_seed.Default.Id));
        Assert.Null(await service.GetPublicAlbumPhotosAsync(_seed.Empty.Id));
        Assert.Null(await service.GetPublicAlbumPhotosAsync(9999));
    }

    [Fact]
    public async Task GetPublicAlbumImageSitemap_ContainsOnlyPublicAlbumPhotos()
    {
        var entries = await NewService().GetPublicAlbumImageSitemapAsync();

        Assert.Equal(
            new[]
            {
                new AlbumImageSitemapEntry(_seed.Older.Id, _seed.Older.Name, _seed.OlderSecond.Id, null, null),
                new AlbumImageSitemapEntry(_seed.Older.Id, _seed.Older.Name, _seed.OlderFirst.Id, null, null),
                new AlbumImageSitemapEntry(_seed.Newer.Id, _seed.Newer.Name, _seed.NewerPhoto.Id, null, null),
            }.OrderBy(entry => entry.PhotoId),
            entries.OrderBy(entry => entry.PhotoId));
    }

    [Fact]
    public async Task GetPublicPhotoFile_ReturnsNullForPhotoInDefaultAlbum()
    {
        Assert.Null(await NewService().GetPublicPhotoFileAsync(_seed.DefaultPhoto.Id));
        Assert.Null(await NewService().GetPublicPhotoFileAsync(9999));
    }

    [Fact]
    public async Task GetPublicPhotoFile_ReturnsKeyAndTypeForPublicPhoto()
    {
        var file = await NewService().GetPublicPhotoFileAsync(_seed.OlderSecond.Id);

        Assert.Equal(new PhotoFile("older/2.png", "image/png"), file);
    }

    [Fact]
    public async Task GetPublicPhotoThumbnailFile_UsesThumbnailKey()
    {
        var file = await NewService().GetPublicPhotoThumbnailFileAsync(_seed.OlderFirst.Id);

        Assert.Equal(new PhotoFile("older/1_thumb.jpg", "image/jpeg"), file);
    }

    [Fact]
    public async Task GetPublicPhotoThumbnailFile_FallsBackToDisplayForLegacyRows()
    {
        var file = await NewService().GetPublicPhotoThumbnailFileAsync(_seed.OlderSecond.Id);

        Assert.Equal(new PhotoFile("older/2.png", "image/png"), file);
    }

    [Fact]
    public async Task GetPublicPhotoThumbnailFile_ReturnsNullForDefaultAlbum()
    {
        Assert.Null(await NewService().GetPublicPhotoThumbnailFileAsync(_seed.DefaultPhoto.Id));
    }
}
