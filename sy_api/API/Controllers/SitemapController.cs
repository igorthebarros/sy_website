using System.Text;
using System.Xml.Linq;
using API.DTOs;
using Microsoft.AspNetCore.Mvc;
using Service.Services;

namespace API.Controllers;

[ApiController]
[Route("")]
public sealed class SitemapController : ControllerBase
{
    private static readonly XNamespace SitemapNamespace = "http://www.sitemaps.org/schemas/sitemap/0.9";
    private static readonly XNamespace ImageNamespace = "http://www.google.com/schemas/sitemap-image/1.1";

    private readonly IAlbumQueryService _albums;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SitemapController> _logger;

    public SitemapController(
        IAlbumQueryService albums,
        IConfiguration configuration,
        ILogger<SitemapController> logger)
    {
        _albums = albums;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> GetSitemap(CancellationToken ct)
    {
        try
        {
            var baseUri = GetPublicBaseUri();
            var entries = await _albums.GetPublicAlbumImageSitemapAsync(ct);
            var urls = entries
                .GroupBy(entry => entry.AlbumId)
                .Select(group => new XElement(
                    SitemapNamespace + "url",
                    new XElement(SitemapNamespace + "loc", AbsoluteUrl(baseUri, $"/albums/{group.Key}")),
                    group.Select(entry => new XElement(
                        ImageNamespace + "image",
                        new XElement(
                            ImageNamespace + "loc",
                            AbsoluteUrl(baseUri, PhotoUrls.Content(entry.PhotoId))),
                        new XElement(ImageNamespace + "title", entry.AltText ?? entry.AlbumName),
                        entry.Caption is null
                            ? null
                            : new XElement(ImageNamespace + "caption", entry.Caption)))));

            var document = new XDocument(
                new XDeclaration("1.0", "UTF-8", null),
                new XElement(
                    SitemapNamespace + "urlset",
                    new XAttribute(XNamespace.Xmlns + "image", ImageNamespace),
                    urls));

            Response.Headers.CacheControl = "public, max-age=300";
            return Content(document.ToString(SaveOptions.DisableFormatting), "application/xml", Encoding.UTF8);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return StatusCode(499);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to generate image sitemap");
            return Problem(title: "Failed to generate sitemap.", statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    [HttpGet("/robots.txt")]
    public IActionResult GetRobots()
    {
        try
        {
            var baseUri = GetPublicBaseUri();
            Response.Headers.CacheControl = "public, max-age=300";
            return Content(
                $"User-agent: *\nAllow: /\nSitemap: {AbsoluteUrl(baseUri, "/sitemap.xml")}\n",
                "text/plain",
                Encoding.UTF8);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to generate robots.txt");
            return Problem(title: "Failed to generate robots.txt.", statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    private Uri GetPublicBaseUri()
    {
        var value = _configuration["Seo:PublicBaseUrl"];
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https")
            || !string.IsNullOrEmpty(uri.UserInfo)
            || uri.AbsolutePath != "/"
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment))
        {
            throw new InvalidOperationException("Seo:PublicBaseUrl must be an HTTP(S) origin without a path.");
        }

        return uri;
    }

    private static string AbsoluteUrl(Uri baseUri, string path) => new Uri(baseUri, path).AbsoluteUri;
}
