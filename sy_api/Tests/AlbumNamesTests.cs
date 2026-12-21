using Service.Services;

namespace Tests;

public class AlbumNamesTests
{
    [Theory]
    [InlineData("wedding-2026", "wedding-2026")]
    [InlineData("../private", "-private")]
    [InlineData("family/photos", "family-photos")]
    [InlineData("   ", "default")]
    public void Sanitize_ProducesSafeFolderNames(string albumName, string expectedAlbumName)
    {
        Assert.Equal(expectedAlbumName, AlbumNames.Sanitize(albumName));
    }
}
