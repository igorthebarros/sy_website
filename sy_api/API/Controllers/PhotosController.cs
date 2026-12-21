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
        public Task<IActionResult> GetPhotoContent(int id, CancellationToken ct) =>
            ServeAsync(id, _albums.GetPublicPhotoFileAsync, ct);

        [HttpGet("{id:int}/thumbnail")]
        public Task<IActionResult> GetPhotoThumbnail(int id, CancellationToken ct) =>
            ServeAsync(id, _albums.GetPublicPhotoThumbnailFileAsync, ct);

        private async Task<IActionResult> ServeAsync(
            int id, Func<int, CancellationToken, Task<PhotoFile?>> findFile, CancellationToken ct)
        {
            try
            {
                var file = await findFile(id, ct);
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
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // The visitor left the page: nobody is waiting for this response.
                return StatusCode(AlbumsController.ClientClosedRequest);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to serve photo {PhotoId}", id);
                return Problem(title: "Failed to load photo.", statusCode: StatusCodes.Status500InternalServerError);
            }
        }
    }
}
