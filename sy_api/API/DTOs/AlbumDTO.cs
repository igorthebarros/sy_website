namespace API.DTOs
{
    /// <summary>Public album; its name is the title selected with the Telegram /shoot command.</summary>
    public record AlbumDto(
        int Id,
        string Name,
        DateTime CreatedAt,
        int PhotoCount,
        string CoverPhotoUrl,
        string? Description,
        string? Location,
        string? CoverPhotoAltText);

    /// <summary><see cref="Url"/> is the display variant (≤ 2048 px); width/height are its size, null for legacy rows.</summary>
    public record PhotoDto(
        int Id,
        string Url,
        string ThumbnailUrl,
        int? Width,
        int? Height,
        DateTime UploadedAt,
        string? AltText,
        string? Caption);

    public static class PhotoUrls
    {
        public static string Content(int photoId) => $"/api/photos/{photoId}/content";

        public static string Thumbnail(int photoId) => $"/api/photos/{photoId}/thumbnail";
    }
}
