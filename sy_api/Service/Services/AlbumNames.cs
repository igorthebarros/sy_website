using System.Text.RegularExpressions;

namespace Service.Services
{
    public static class AlbumNames
    {
        /// <summary>Album used when a photo arrives before any <c>/shoot</c>; never shown publicly.</summary>
        public const string Default = "default";

        /// <summary>Turns a <c>/shoot</c> argument into a safe single folder name.</summary>
        public static string Sanitize(string? albumName)
        {
            if (string.IsNullOrWhiteSpace(albumName))
            {
                return Default;
            }

            var invalidCharacters = Path.GetInvalidFileNameChars();
            var sanitizedCharacters = albumName
                .Trim()
                .Select(character => invalidCharacters.Contains(character) || character == Path.DirectorySeparatorChar || character == Path.AltDirectorySeparatorChar
                    ? '-'
                    : character)
                .ToArray();

            var sanitizedAlbumName = new string(sanitizedCharacters)
                .Replace("..", "-")
                .Replace("--", "-")
                .Trim(' ', '.');

            sanitizedAlbumName = Regex.Replace(sanitizedAlbumName, "-{2,}", "-");

            return string.IsNullOrWhiteSpace(sanitizedAlbumName)
                ? Default
                : sanitizedAlbumName;
        }
    }
}
