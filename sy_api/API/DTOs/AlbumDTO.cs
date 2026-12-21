namespace API.DTOs
{
    /// <summary>Public album. Deliberately has no name: the internal /shoot name may identify clients.</summary>
    public record AlbumDto(int Id, DateTime CreatedAt, int PhotoCount, string CoverPhotoUrl);

    /// <summary><see cref="Url"/> is the display variant (≤ 2048 px); width/height are its size, null for legacy rows.</summary>
    public record PhotoDto(int Id, string Url, string ThumbnailUrl, int? Width, int? Height, DateTime UploadedAt);

    public static class PhotoUrls
    {
        public static string Content(int photoId) => $"/api/photos/{photoId}/content";

        public static string Thumbnail(int photoId) => $"/api/photos/{photoId}/thumbnail";
    }
}
