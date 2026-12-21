using API.DTOs;
using Microsoft.AspNetCore.Mvc;
using Service.Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/albums")]
    public class AlbumsController : ControllerBase
    {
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

                return Ok(albums
                    .Select(a => new AlbumDto(a.Id, a.CreatedAt, a.PhotoCount, PhotoUrls.Thumbnail(a.CoverPhotoId)))
                    .ToList());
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

                return Ok(photos
                    .Select(p => new PhotoDto(p.Id, PhotoUrls.Content(p.Id), PhotoUrls.Thumbnail(p.Id), p.Width, p.Height, p.UploadedAt))
                    .ToList());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to list photos for album {AlbumId}", id);
                return Problem(title: "Failed to list album photos.", statusCode: StatusCodes.Status500InternalServerError);
            }
        }
    }
}
