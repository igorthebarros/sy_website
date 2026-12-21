using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Tests;

public class SyDbContextTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private static Photo NewPhoto(Photoshoot album, string uniqueId, string key) => new()
    {
        Photoshoot = album,
        StorageKey = key,
        ContentType = "image/jpeg",
        SizeBytes = 3,
        UploadedAt = DateTime.UtcNow,
        TelegramFileUniqueId = uniqueId,
    };

    [Fact]
    public void PhotoshootName_IsUniqueCaseInsensitive()
    {
        using var context = _db.CreateContext();
        context.Photoshoots.Add(new Photoshoot { Name = "Casamento", CreatedAt = DateTime.UtcNow });
        context.SaveChanges();

        context.Photoshoots.Add(new Photoshoot { Name = "casamento", CreatedAt = DateTime.UtcNow });

        Assert.Throws<DbUpdateException>(() => context.SaveChanges());
    }

    [Fact]
    public void TelegramFileUniqueId_IsUniquePerAlbum()
    {
        using var context = _db.CreateContext();
        var album = new Photoshoot { Name = "a", CreatedAt = DateTime.UtcNow };
        context.Photos.Add(NewPhoto(album, "same-id", "a/1.jpg"));
        context.SaveChanges();

        context.Photos.Add(NewPhoto(album, "same-id", "a/2.jpg"));

        Assert.Throws<DbUpdateException>(() => context.SaveChanges());
    }

    [Fact]
    public void TelegramFileUniqueId_MayRepeatInAnotherAlbum()
    {
        using var context = _db.CreateContext();
        context.Photos.Add(NewPhoto(new Photoshoot { Name = "a", CreatedAt = DateTime.UtcNow }, "same-id", "a/1.jpg"));
        context.Photos.Add(NewPhoto(new Photoshoot { Name = "b", CreatedAt = DateTime.UtcNow }, "same-id", "b/1.jpg"));

        context.SaveChanges();

        Assert.Equal(2, context.Photos.Count());
    }

    [Fact]
    public void DeletingPhotoshoot_CascadesToPhotos()
    {
        using (var context = _db.CreateContext())
        {
            var album = new Photoshoot { Name = "a", CreatedAt = DateTime.UtcNow };
            context.Photos.Add(NewPhoto(album, "u1", "a/1.jpg"));
            context.Photos.Add(NewPhoto(album, "u2", "a/2.jpg"));
            context.SaveChanges();
        }

        using (var context = _db.CreateContext())
        {
            context.Photoshoots.Remove(context.Photoshoots.Single());
            context.SaveChanges();
        }

        using var check = _db.CreateContext();
        Assert.Equal(0, check.Photos.Count());
    }
}
