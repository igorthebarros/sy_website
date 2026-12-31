using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infrastructure.Persistence
{
    public class SyDbContext : DbContext
    {
        public SyDbContext(DbContextOptions<SyDbContext> options) : base(options)
        {
        }

        public DbSet<Photoshoot> Photoshoots => Set<Photoshoot>();
        public DbSet<Photo> Photos => Set<Photo>();
        public DbSet<ChatAlbum> ChatAlbums => Set<ChatAlbum>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            // All timestamps are written in UTC. SQLite stores them as text without a kind,
            // so mark them as UTC on read; otherwise JSON omits the "Z" and browsers treat
            // the value as local time.
            configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        }

        private sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
        {
            public UtcDateTimeConverter()
                : base(
                    v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
                    v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
            {
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Photoshoot>(album =>
            {
                album.Property(a => a.Name).IsRequired().HasMaxLength(200);
                album.Property(a => a.NormalizedName).IsRequired().HasMaxLength(200);
                album.Property(a => a.Description).HasMaxLength(1000);
                album.Property(a => a.Location).HasMaxLength(100);
                album.HasIndex(a => a.NormalizedName).IsUnique();
                album.HasMany(a => a.Photos)
                    .WithOne(p => p.Photoshoot)
                    .HasForeignKey(p => p.PhotoshootId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Photo>(photo =>
            {
                photo.Property(p => p.StorageKey).IsRequired().HasMaxLength(400);
                photo.HasIndex(p => p.StorageKey).IsUnique();
                photo.Property(p => p.ThumbnailKey).HasMaxLength(400);
                photo.Property(p => p.OriginalFileName).HasMaxLength(255);
                photo.Property(p => p.AltText).HasMaxLength(500);
                photo.Property(p => p.Caption).HasMaxLength(1024);
                photo.Property(p => p.ContentType).IsRequired().HasMaxLength(50);
                photo.Property(p => p.TelegramFileUniqueId).IsRequired().HasMaxLength(100);
                // The same Telegram file may be added to several albums, but only once per album.
                photo.HasIndex(p => new { p.PhotoshootId, p.TelegramFileUniqueId }).IsUnique();
                photo.HasIndex(p => new { p.PhotoshootId, p.UploadedAt });
            });

            modelBuilder.Entity<ChatAlbum>(chat =>
            {
                chat.HasKey(c => c.ChatId);
                chat.Property(c => c.ChatId).HasMaxLength(50);
                chat.HasOne(c => c.Photoshoot)
                    .WithMany()
                    .HasForeignKey(c => c.PhotoshootId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
