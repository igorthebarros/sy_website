using Microsoft.EntityFrameworkCore;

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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Photoshoot>(album =>
            {
                album.Property(a => a.Name).IsRequired().HasMaxLength(200).UseCollation("NOCASE");
                album.HasIndex(a => a.Name).IsUnique();
                album.HasMany(a => a.Photos)
                    .WithOne(p => p.Photoshoot)
                    .HasForeignKey(p => p.PhotoshootId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Photo>(photo =>
            {
                photo.Property(p => p.StorageKey).IsRequired().HasMaxLength(400);
                photo.HasIndex(p => p.StorageKey).IsUnique();
                photo.Property(p => p.OriginalFileName).HasMaxLength(255);
                photo.Property(p => p.ContentType).IsRequired().HasMaxLength(50);
                photo.Property(p => p.TelegramFileUniqueId).IsRequired().HasMaxLength(100);
                photo.HasIndex(p => p.TelegramFileUniqueId).IsUnique();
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
