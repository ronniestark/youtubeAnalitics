using Microsoft.EntityFrameworkCore;
using YouTubeStats.Api.Models;

namespace YouTubeStats.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Channel> Channels => Set<Channel>();
    public DbSet<Video> Videos => Set<Video>();
    public DbSet<VideoStatsSnapshot> VideoStatsSnapshots => Set<VideoStatsSnapshot>();
    public DbSet<ChannelStatsSnapshot> ChannelStatsSnapshots => Set<ChannelStatsSnapshot>();
    public DbSet<ContentRecommendation> ContentRecommendations => Set<ContentRecommendation>();
    public DbSet<YouTubeAuthToken> YouTubeAuthTokens => Set<YouTubeAuthToken>();

    // Todas las fechas se leen como UTC (con "Z" en el JSON) en vez de Kind.Unspecified.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ---------- Channel ----------
        modelBuilder.Entity<Channel>(e =>
        {
            e.HasIndex(c => c.YouTubeChannelId).IsUnique();
            e.Property(c => c.YouTubeChannelId).HasMaxLength(64).IsRequired();
            e.Property(c => c.Title).HasMaxLength(200).IsRequired();
            e.Property(c => c.Handle).HasMaxLength(100);
            e.Property(c => c.ThumbnailUrl).HasMaxLength(500);
            e.Property(c => c.Country).HasMaxLength(8);
            e.Property(c => c.UploadsPlaylistId).HasMaxLength(64);
        });

        // ---------- Video ----------
        modelBuilder.Entity<Video>(e =>
        {
            e.HasIndex(v => v.YouTubeVideoId).IsUnique();
            e.HasIndex(v => new { v.IsShort, v.ViewCount });   // para "Shorts más vistos"
            e.HasIndex(v => v.PublishedAt);

            e.Property(v => v.YouTubeVideoId).HasMaxLength(32).IsRequired();
            e.Property(v => v.YouTubeChannelId).HasMaxLength(64).IsRequired();
            e.Property(v => v.ChannelTitle).HasMaxLength(200);
            e.Property(v => v.Title).HasMaxLength(200).IsRequired();
            e.Property(v => v.CategoryId).HasMaxLength(10);
            e.Property(v => v.ThumbnailUrl).HasMaxLength(500);
            e.Property(v => v.DefaultLanguage).HasMaxLength(16);
            e.Property(v => v.Source).HasConversion<string>().HasMaxLength(20);
            e.Property(v => v.DiscoveryQuery).HasMaxLength(200);
            e.Property(v => v.DiscoveryRegion).HasMaxLength(8);

            // Las propiedades calculadas no son columnas
            e.Ignore(v => v.EngagementRate);
            e.Ignore(v => v.ViewsPerDay);

            e.HasOne(v => v.Channel)
             .WithMany(c => c.Videos)
             .HasForeignKey(v => v.ChannelId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // ---------- Snapshots ----------
        modelBuilder.Entity<VideoStatsSnapshot>(e =>
        {
            e.HasIndex(s => new { s.VideoId, s.CapturedAt });
            e.HasOne(s => s.Video)
             .WithMany(v => v.Snapshots)
             .HasForeignKey(s => s.VideoId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChannelStatsSnapshot>(e =>
        {
            e.HasIndex(s => new { s.ChannelId, s.CapturedAt });
            e.HasOne(s => s.Channel)
             .WithMany(c => c.Snapshots)
             .HasForeignKey(s => s.ChannelId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ---------- Recomendaciones ----------
        modelBuilder.Entity<ContentRecommendation>(e =>
        {
            e.HasIndex(r => new { r.ChannelId, r.CreatedAt });
            e.Property(r => r.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.Title).HasMaxLength(200).IsRequired();
            e.Property(r => r.Detail).HasMaxLength(2000).IsRequired();
            e.Property(r => r.BasedOn).HasMaxLength(300);
            e.HasOne(r => r.Channel)
             .WithMany(c => c.Recommendations)
             .HasForeignKey(r => r.ChannelId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ---------- Token OAuth de YouTube Analytics (una sola cuenta conectada) ----------
        modelBuilder.Entity<YouTubeAuthToken>(e =>
        {
            e.HasIndex(t => t.YouTubeChannelId).IsUnique();
            e.Property(t => t.YouTubeChannelId).HasMaxLength(64).IsRequired();
            e.Property(t => t.ChannelTitle).HasMaxLength(200).IsRequired();
            // Los tokens cifrados con Data Protection son más largos que el token original.
            e.Property(t => t.ProtectedRefreshToken).IsRequired();   // nvarchar(max)
            e.Property(t => t.ProtectedAccessToken);                 // nvarchar(max)
            e.Property(t => t.Scopes).HasMaxLength(1000).IsRequired();
        });
    }
}
