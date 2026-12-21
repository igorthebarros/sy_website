using System.Text.RegularExpressions;

namespace Service.Services
{
    public static class AlbumNames
    {
        /// <summary>Album used when a photo arrives before any <c>/shoot</c>; never shown publicly.</summary>
        public const string Default = "default";

        /// <summary>Longest album folder name; keeps paths well under file-system limits (255 per name on NTFS).</summary>
        public const int MaxLength = 100;

        /// <summary>Turns a <c>/shoot</c> argument into a safe single folder name.</summary>
        /// <param name="capLength">
        /// False only to recognise albums stored before names were capped at <see cref="MaxLength"/>.
        /// </param>
        public static string Sanitize(string? albumName, bool capLength = true)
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

            if (capLength && sanitizedAlbumName.Length > MaxLength)
            {
                sanitizedAlbumName = sanitizedAlbumName[..MaxLength].TrimEnd('-', '.', ' ');
            }

            return string.IsNullOrWhiteSpace(sanitizedAlbumName)
                ? Default
                : sanitizedAlbumName;
        }
    }
}
