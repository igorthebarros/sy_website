using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Service.Services
{
    public interface IAlbumStore
    {
        /// <summary>Creates or reuses the album (case-insensitive) and makes it active for the chat.</summary>
        Task<Photoshoot> SetActiveAlbumAsync(string chatId, string albumName, CancellationToken ct = default);

        /// <summary>The chat's active album, or the <c>default</c> album when none was chosen.</summary>
        Task<Photoshoot> GetActiveAlbumAsync(string chatId, CancellationToken ct = default);
    }

    public class AlbumStore : IAlbumStore
    {
        private readonly SyDbContext _db;

        public AlbumStore(SyDbContext db)
        {
            _db = db;
        }

        public async Task<Photoshoot> SetActiveAlbumAsync(string chatId, string albumName, CancellationToken ct = default)
        {
            var album = await GetOrCreateAlbumAsync(AlbumNames.Sanitize(albumName), ct);

            var chat = await _db.ChatAlbums.FindAsync(new object[] { chatId }, ct);
            if (chat is null)
            {
                chat = new ChatAlbum { ChatId = chatId };
                _db.ChatAlbums.Add(chat);
            }

            chat.PhotoshootId = album.Id;
            chat.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            return album;
        }

        public async Task<Photoshoot> GetActiveAlbumAsync(string chatId, CancellationToken ct = default)
        {
            var album = await _db.ChatAlbums
                .Where(c => c.ChatId == chatId)
                .Select(c => c.Photoshoot)
                .FirstOrDefaultAsync(ct);

            return album ?? await GetOrCreateAlbumAsync(AlbumNames.Default, ct);
        }

        private async Task<Photoshoot> GetOrCreateAlbumAsync(string name, CancellationToken ct)
        {
            // Name uses the NOCASE collation, so this comparison is case-insensitive in SQLite.
            var album = await _db.Photoshoots.FirstOrDefaultAsync(a => a.Name == name, ct);
            if (album is not null)
            {
                return album;
            }

            album = new Photoshoot { Name = name, CreatedAt = DateTime.UtcNow };
            _db.Photoshoots.Add(album);
            await _db.SaveChangesAsync(ct);

            return album;
        }
    }
}
