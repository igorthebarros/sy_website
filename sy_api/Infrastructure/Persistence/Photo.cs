namespace Infrastructure.Persistence
{
    public class Photo
    {
        public int Id { get; set; }
        public int PhotoshootId { get; set; }
        public Photoshoot Photoshoot { get; set; } = null!;

        /// <summary>Relative key in <c>IPhotoStorage</c>, e.g. "album/3f2c....jpg". Never public.</summary>
        public string StorageKey { get; set; } = string.Empty;

        /// <summary>Relative key of the reduced thumbnail (≤ 600 px). Null for rows stored before Wave 4.</summary>
        public string? ThumbnailKey { get; set; }

        /// <summary>Display variant width/height in pixels. Null for rows stored before Wave 4.</summary>
        public int? Width { get; set; }

        public int? Height { get; set; }

        /// <summary>File name as sent in Telegram (documents only).</summary>
        public string? OriginalFileName { get; set; }

        public string? AltText { get; set; }

        public string? Caption { get; set; }

        public string ContentType { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public DateTime UploadedAt { get; set; }

        /// <summary>Telegram <c>file_unique_id</c>; used to ignore re-delivered updates.</summary>
        public string TelegramFileUniqueId { get; set; } = string.Empty;
    }
}
