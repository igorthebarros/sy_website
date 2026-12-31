using API.DTOs;
using Microsoft.AspNetCore.Mvc;
using Service.Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/albums")]
    public class AlbumsController : ControllerBase
    {
        /// <summary>Non-standard "Client Closed Request" status (nginx convention), used for cancelled requests.</summary>
        internal const int ClientClosedRequest = 499;
        private const string MetadataCacheControl = "public, max-age=30";

        private readonly IAlbumQueryService _albums;
        private readonly ILogger<AlbumsController> _logger;

        public AlbumsController(IAlbumQueryService albums, ILogger<AlbumsController> logger)
        {
            _albums = albums;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAlbums(CancellationToken ct)
        {
            try
            {
                var albums = await _albums.GetPublicAlbumsAsync(ct);

                Response.Headers.CacheControl = MetadataCacheControl;
                return Ok(albums
                    .Select(a => new AlbumDto(
                        a.Id,
                        a.Name,
                        a.CreatedAt,
                        a.PhotoCount,
                        PhotoUrls.Content(a.CoverPhotoId),
                        a.Description,
                        a.Location,
                        a.CoverPhotoAltText))
                    .ToList());
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // The visitor left the page: nobody is waiting for this response.
                return StatusCode(ClientClosedRequest);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to list albums");
                return Problem(title: "Failed to list albums.", statusCode: StatusCodes.Status500InternalServerError);
            }
        }

        [HttpGet("{id:int}/photos")]
        public async Task<IActionResult> GetAlbumPhotos(int id, CancellationToken ct)
        {
            try
            {
                var photos = await _albums.GetPublicAlbumPhotosAsync(id, ct);

                if (photos is null)
                {
                    return NotFound();
                }

                Response.Headers.CacheControl = MetadataCacheControl;
                return Ok(photos
                    .Select(p => new PhotoDto(
                        p.Id,
                        PhotoUrls.Content(p.Id),
                        PhotoUrls.Thumbnail(p.Id),
                        p.Width,
                        p.Height,
                        p.UploadedAt,
                        p.AltText,
                        p.Caption))
                    .ToList());
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // The visitor left the page: nobody is waiting for this response.
                return StatusCode(ClientClosedRequest);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to list photos for album {AlbumId}", id);
                return Problem(title: "Failed to list album photos.", statusCode: StatusCodes.Status500InternalServerError);
            }
        }
    }
}
