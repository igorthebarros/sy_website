namespace API.DTOs
{
    /// <summary>Public album. Deliberately has no name: the internal /shoot name may identify clients.</summary>
    public record AlbumDto(int Id, DateTime CreatedAt, int PhotoCount, string CoverPhotoUrl);

    public record PhotoDto(int Id, string Url, DateTime UploadedAt);

    public static class PhotoUrls
    {
        public static string Content(int photoId) => $"/api/photos/{photoId}/content";
    }
}
