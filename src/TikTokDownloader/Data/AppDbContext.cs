using Microsoft.EntityFrameworkCore;
using TikTokDownloader.Models;

namespace TikTokDownloader.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<DownloadRecord> DownloadRecords { get; set; }
    public DbSet<SavedVideo> SavedVideos { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<DownloadRecord>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TikTokUrl).IsRequired();
            entity.Property(e => e.DownloadedAt).HasDefaultValueSql("datetime('now')");
        });

        modelBuilder.Entity<SavedVideo>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).IsRequired();
            entity.Property(e => e.FilePath).IsRequired();
            entity.Property(e => e.DownloadedAt).HasDefaultValueSql("datetime('now')");
        });
    }
}
