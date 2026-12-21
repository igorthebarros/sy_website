namespace Infrastructure.Persistence
{
    /// <summary>The album currently selected with <c>/shoot</c> in a Telegram chat.</summary>
    public class ChatAlbum
    {
        public string ChatId { get; set; } = string.Empty;
        public int PhotoshootId { get; set; }
        public Photoshoot Photoshoot { get; set; } = null!;
        public DateTime UpdatedAt { get; set; }
    }
}
