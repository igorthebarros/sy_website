using Service.Services;

namespace Tests;

public class AlbumStoreTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private AlbumStore NewStore() => new(_db.CreateContext());

    [Fact]
    public async Task SetActiveAlbum_CreatesAlbumAndReturnsSanitizedName()
    {
        var album = await NewStore().SetActiveAlbumAsync("chat-1", "../wedding");

        Assert.Equal("-wedding", album.Name);
        using var check = _db.CreateContext();
        Assert.Single(check.Photoshoots);
    }

    [Fact]
    public async Task SetActiveAlbum_SameNameDifferentCase_ReusesAlbum()
    {
        var store = NewStore();

        var first = await store.SetActiveAlbumAsync("chat-1", "Casamento");
        var second = await store.SetActiveAlbumAsync("chat-1", "casamento");

        Assert.Equal(first.Id, second.Id);
        using var check = _db.CreateContext();
        Assert.Single(check.Photoshoots);
    }

    [Theory]
    [InlineData("Ágata", "ágata")]
    [InlineData("CONCEIÇÃO", "conceição")]
    public async Task SetActiveAlbum_AccentedNameDifferentCase_ReusesAlbum(string first, string second)
    {
        var store = NewStore();

        var a = await store.SetActiveAlbumAsync("chat-1", first);
        var b = await store.SetActiveAlbumAsync("chat-1", second);

        Assert.Equal(a.Id, b.Id);
        using var check = _db.CreateContext();
        Assert.Single(check.Photoshoots);
    }

    [Fact]
    public async Task GetActiveAlbum_WithoutShoot_ReturnsDefaultAlbum()
    {
        var first = await NewStore().GetActiveAlbumAsync("chat-1");
        var second = await NewStore().GetActiveAlbumAsync("chat-1");

        Assert.Equal(AlbumNames.Default, first.Name);
        Assert.Equal(first.Id, second.Id);
        using var check = _db.CreateContext();
        Assert.Single(check.Photoshoots);
    }

    [Fact]
    public async Task ActiveAlbum_SurvivesNewContext()
    {
        var set = await NewStore().SetActiveAlbumAsync("chat-1", "keep");

        var read = await NewStore().GetActiveAlbumAsync("chat-1");

        Assert.Equal(set.Id, read.Id);
        Assert.Equal("keep", read.Name);
    }

    [Fact]
    public async Task ActiveAlbum_IsPerChat()
    {
        var store = NewStore();
        await store.SetActiveAlbumAsync("1", "a");
        await store.SetActiveAlbumAsync("2", "b");

        Assert.Equal("a", (await NewStore().GetActiveAlbumAsync("1")).Name);
        Assert.Equal("b", (await NewStore().GetActiveAlbumAsync("2")).Name);
    }

    [Fact]
    public async Task SetActiveAlbum_ReusesAlbumStoredWithALongNameBeforeTheCap()
    {
        var longName = new string('a', 150);
        int legacyId;
        using (var context = _db.CreateContext())
        {
            // Stored before album names were capped at AlbumNames.MaxLength.
            var legacy = new Infrastructure.Persistence.Photoshoot { Name = longName, CreatedAt = DateTime.UtcNow };
            context.Photoshoots.Add(legacy);
            context.SaveChanges();
            legacyId = legacy.Id;
        }

        var album = await NewStore().SetActiveAlbumAsync("chat-1", longName);

        Assert.Equal(legacyId, album.Id);
        using var check = _db.CreateContext();
        Assert.Single(check.Photoshoots);
    }
}
