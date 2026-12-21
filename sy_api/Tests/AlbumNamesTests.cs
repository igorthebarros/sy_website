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

    [Fact]
    public void Sanitize_CapsVeryLongNames()
    {
        var sanitized = AlbumNames.Sanitize(new string('a', 300));

        Assert.Equal(AlbumNames.MaxLength, sanitized.Length);
        Assert.True(AlbumNames.MaxLength <= 100);
    }

    [Fact]
    public void Sanitize_DoesNotEndWithASeparatorAfterCapping()
    {
        var sanitized = AlbumNames.Sanitize(new string('a', AlbumNames.MaxLength - 1) + "/bbb");

        Assert.False(sanitized.EndsWith('-') || sanitized.EndsWith('.') || sanitized.EndsWith(' '), sanitized);
    }
}
