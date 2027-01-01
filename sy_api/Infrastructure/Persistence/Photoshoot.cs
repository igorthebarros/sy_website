using System.Text;

namespace Infrastructure.Persistence
{
    /// <summary>
    /// An album created by the photographer with <c>/shoot &lt;name&gt;</c>.
    /// <see cref="Name"/> is also used as the public portfolio title.
    /// </summary>
    public class Photoshoot
    {
        private string _name = string.Empty;

        public int Id { get; set; }

        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                NormalizedName = NormalizeKey(value);
            }
        }

        /// <summary>
        /// Case-insensitive lookup key (Unicode-aware, unlike SQLite's NOCASE which only folds A–Z),
        /// so "Ágata" and "ágata" are the same album. Unique.
        /// </summary>
        public string NormalizedName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string? Location { get; set; }

        public DateTime CreatedAt { get; set; }
        public List<Photo> Photos { get; set; } = new();

        public static string NormalizeKey(string name) =>
            name.Normalize(NormalizationForm.FormC).ToUpperInvariant();
    }
}
