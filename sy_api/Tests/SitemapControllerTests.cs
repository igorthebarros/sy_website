using System.Xml.Linq;
using API.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Service.Services;

namespace Tests;

public sealed class SitemapControllerTests : IDisposable
{
    private readonly SeededAlbums _seed = new();

    public void Dispose() => _seed.Dispose();

    private SitemapController NewController() =>
        new(
            new AlbumQueryService(_seed.Db.CreateContext()),
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Seo:PublicBaseUrl"] = "https://portfolio.example",
                })
                .Build(),
            NullLogger<SitemapController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };

    [Fact]
    public async Task GetSitemap_UsesPublicOriginAndOnlyPublicAlbumsAndImages()
    {
        using (var context = _seed.Db.CreateContext())
        {
            var photo = context.Photos.Single(item => item.Id == _seed.OlderFirst.Id);
            photo.AltText = "Retrato ao ar livre";
            photo.Caption = "Uma tarde de verão.";
            await context.SaveChangesAsync();
        }

        var controller = NewController();
        var result = Assert.IsType<ContentResult>(await controller.GetSitemap(CancellationToken.None));
        var document = XDocument.Parse(result.Content!);
        XNamespace sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";
        XNamespace image = "http://www.google.com/schemas/sitemap-image/1.1";
        var urls = document.Root!.Elements(sitemap + "url").ToArray();

        Assert.Equal(2, urls.Length);
        Assert.Contains(urls, url => (string?)url.Element(sitemap + "loc") == $"https://portfolio.example/albums/{_seed.Older.Id}");
        Assert.Contains(urls, url => (string?)url.Element(sitemap + "loc") == $"https://portfolio.example/albums/{_seed.Newer.Id}");
        var images = urls.SelectMany(url => url.Elements(image + "image")).ToArray();
        Assert.Equal(3, images.Length);
        Assert.DoesNotContain(
            images.Select(item => (string?)item.Element(image + "loc")),
            location => location!.EndsWith($"/{_seed.DefaultPhoto.Id}/content", StringComparison.Ordinal));
        Assert.Contains(images, item => (string?)item.Element(image + "title") == "Retrato ao ar livre");
        Assert.Contains(images, item => (string?)item.Element(image + "caption") == "Uma tarde de verão.");
        Assert.Equal("public, max-age=300", controller.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public void GetRobots_AdvertisesTheConfiguredSitemapUrl()
    {
        var controller = NewController();
        var result = Assert.IsType<ContentResult>(controller.GetRobots());

        Assert.Contains("Sitemap: https://portfolio.example/sitemap.xml", result.Content);
        Assert.Equal("public, max-age=300", controller.Response.Headers.CacheControl.ToString());
    }
}
