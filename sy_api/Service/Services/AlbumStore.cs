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
            var name = AlbumNames.Sanitize(albumName);

            // Albums created before names were capped keep their full name: reuse such an album
            // instead of creating a second one under the shortened name.
            var uncapped = AlbumNames.Sanitize(albumName, capLength: false);
            var album = (uncapped != name ? await FindAlbumAsync(uncapped, ct) : null)
                ?? await GetOrCreateAlbumAsync(name, ct);

            var chat = await _db.ChatAlbums.FindAsync(new object[] { chatId }, ct);
            if (chat is null)
            {
                chat = new ChatAlbum { ChatId = chatId };
                _db.ChatAlbums.Add(chat);
            }

            chat.PhotoshootId = album.Id;
            chat.UpdatedAt = DateTime.UtcNow;
            await SaveOrResetAsync(ct);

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

        private Task<Photoshoot?> FindAlbumAsync(string name, CancellationToken ct)
        {
            var key = Photoshoot.NormalizeKey(name);
            return _db.Photoshoots.FirstOrDefaultAsync(a => a.NormalizedName == key, ct);
        }

        private async Task<Photoshoot> GetOrCreateAlbumAsync(string name, CancellationToken ct)
        {
            var album = await FindAlbumAsync(name, ct);
            if (album is not null)
            {
                return album;
            }

            album = new Photoshoot { Name = name, CreatedAt = DateTime.UtcNow };
            _db.Photoshoots.Add(album);
            await SaveOrResetAsync(ct);

            return album;
        }

        private async Task SaveOrResetAsync(CancellationToken ct)
        {
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch
            {
                // The context is shared with the rest of the request; drop the failed
                // changes so a later SaveChanges does not try to write them again.
                _db.ChangeTracker.Clear();
                throw;
            }
        }
    }
}
