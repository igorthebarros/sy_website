namespace Infrastructure.Persistence
{
    /// <summary>
    /// An album created by the photographer with <c>/shoot &lt;name&gt;</c>.
    /// <see cref="Name"/> is internal only: it may contain client names and must never
    /// be returned by the public API.
    /// </summary>
    public class Photoshoot
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public List<Photo> Photos { get; set; } = new();
    }
}
