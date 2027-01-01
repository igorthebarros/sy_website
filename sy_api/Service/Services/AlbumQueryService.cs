using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Service.Services
{
    public record AlbumSummary(
        int Id,
        string Name,
        DateTime CreatedAt,
        int PhotoCount,
        int CoverPhotoId,
        string? CoverPhotoAltText,
        string? Description,
        string? Location);

    public record PhotoSummary(
        int Id,
        DateTime UploadedAt,
        int? Width,
        int? Height,
        string? AltText,
        string? Caption);

    public record AlbumImageSitemapEntry(
        int AlbumId,
        string AlbumName,
        int PhotoId,
        string? AltText,
        string? Caption);

    public record PhotoFile(string StorageKey, string ContentType);

    /// <summary>
    /// Read model for the public portfolio. An album is public when it is not the
    /// <c>default</c> album and has at least one photo. Its <c>/shoot</c> name is its public title.
    /// </summary>
    public interface IAlbumQueryService
    {
        Task<IReadOnlyList<AlbumSummary>> GetPublicAlbumsAsync(CancellationToken ct = default);

        /// <returns><c>null</c> when the album does not exist or is not public.</returns>
        Task<IReadOnlyList<PhotoSummary>?> GetPublicAlbumPhotosAsync(int albumId, CancellationToken ct = default);

        Task<IReadOnlyList<AlbumImageSitemapEntry>> GetPublicAlbumImageSitemapAsync(CancellationToken ct = default);

        /// <returns><c>null</c> when the photo does not exist or belongs to a non-public album.</returns>
        Task<PhotoFile?> GetPublicPhotoFileAsync(int photoId, CancellationToken ct = default);

        /// <returns>The thumbnail, or the display file for rows stored before thumbnails existed;
        /// <c>null</c> when the photo does not exist or belongs to a non-public album.</returns>
        Task<PhotoFile?> GetPublicPhotoThumbnailFileAsync(int photoId, CancellationToken ct = default);
    }

    public class AlbumQueryService : IAlbumQueryService
    {
        private readonly SyDbContext _db;

        public AlbumQueryService(SyDbContext db)
        {
            _db = db;
        }

        private static readonly string DefaultKey = Photoshoot.NormalizeKey(AlbumNames.Default);

        private IQueryable<Photoshoot> PublicAlbums =>
            _db.Photoshoots.AsNoTracking().Where(a => a.NormalizedName != DefaultKey && a.Photos.Any());

        public async Task<IReadOnlyList<AlbumSummary>> GetPublicAlbumsAsync(CancellationToken ct = default)
        {
            return await PublicAlbums
                .OrderByDescending(a => a.CreatedAt)
                .ThenByDescending(a => a.Id)
                .Select(a => new AlbumSummary(
                    a.Id,
                    a.Name,
                    a.CreatedAt,
                    a.Photos.Count,
                    a.Photos.OrderBy(p => p.UploadedAt).ThenBy(p => p.Id).Select(p => p.Id).First(),
                    a.Photos.OrderBy(p => p.UploadedAt).ThenBy(p => p.Id).Select(p => p.AltText).First(),
                    a.Description,
                    a.Location))
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<PhotoSummary>?> GetPublicAlbumPhotosAsync(int albumId, CancellationToken ct = default)
        {
            if (!await PublicAlbums.AnyAsync(a => a.Id == albumId, ct))
            {
                return null;
            }

            return await _db.Photos.AsNoTracking()
                .Where(p => p.PhotoshootId == albumId)
                .OrderBy(p => p.UploadedAt)
                .ThenBy(p => p.Id)
                .Select(p => new PhotoSummary(p.Id, p.UploadedAt, p.Width, p.Height, p.AltText, p.Caption))
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<AlbumImageSitemapEntry>> GetPublicAlbumImageSitemapAsync(
            CancellationToken ct = default)
        {
            return await (
                from album in PublicAlbums
                join photo in _db.Photos.AsNoTracking() on album.Id equals photo.PhotoshootId
                select new AlbumImageSitemapEntry(album.Id, album.Name, photo.Id, photo.AltText, photo.Caption))
                .ToListAsync(ct);
        }

        public async Task<PhotoFile?> GetPublicPhotoFileAsync(int photoId, CancellationToken ct = default)
        {
            return await _db.Photos.AsNoTracking()
                .Where(p => p.Id == photoId && p.Photoshoot.NormalizedName != DefaultKey)
                .Select(p => new PhotoFile(p.StorageKey, p.ContentType))
                .FirstOrDefaultAsync(ct);
        }

        public async Task<PhotoFile?> GetPublicPhotoThumbnailFileAsync(int photoId, CancellationToken ct = default)
        {
            return await _db.Photos.AsNoTracking()
                .Where(p => p.Id == photoId && p.Photoshoot.NormalizedName != DefaultKey)
                .Select(p => p.ThumbnailKey != null
                    ? new PhotoFile(p.ThumbnailKey, "image/jpeg")
                    : new PhotoFile(p.StorageKey, p.ContentType))
                .FirstOrDefaultAsync(ct);
        }
    }
}
