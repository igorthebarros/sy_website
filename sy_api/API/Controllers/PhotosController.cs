using Infrastructure.Storage;
using Microsoft.AspNetCore.Mvc;
using Service.Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/photos")]
    public class PhotosController : ControllerBase
    {
        // Published photos never change, so browsers and CDNs may cache them for a year.
        private const string ImmutableCacheControl = "public, max-age=31536000, immutable";

        private readonly IAlbumQueryService _albums;
        private readonly IPhotoStorage _storage;
        private readonly ILogger<PhotosController> _logger;

        public PhotosController(IAlbumQueryService albums, IPhotoStorage storage, ILogger<PhotosController> logger)
        {
            _albums = albums;
            _storage = storage;
            _logger = logger;
        }

        [HttpGet("{id:int}/content")]
        public async Task<IActionResult> GetPhotoContent(int id, CancellationToken ct)
        {
            try
            {
                var file = await _albums.GetPublicPhotoFileAsync(id, ct);
                if (file is null)
                {
                    return NotFound();
                }

                var stream = await _storage.OpenReadAsync(file.StorageKey, ct);
                if (stream is null)
                {
                    _logger.LogWarning("Photo {PhotoId} is registered but its file is missing", id);
                    return NotFound();
                }

                Response.Headers.CacheControl = ImmutableCacheControl;
                return File(stream, file.ContentType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to serve photo {PhotoId}", id);
                return Problem(title: "Failed to load photo.", statusCode: StatusCodes.Status500InternalServerError);
            }
        }
    }
}
