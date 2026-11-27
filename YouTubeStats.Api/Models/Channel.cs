namespace YouTubeStats.Api.Models;

/// <summary>Un canal de YouTube (el tuyo o uno que quieras comparar).</summary>
public class Channel
{
    public int Id { get; set; }

    /// <summary>Id de YouTube, ej. "UCxxxxxxxxxxxxxxxxxxxxxx".</summary>
    public string YouTubeChannelId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Handle { get; set; }              // ej. "@micanal"
    public string? ThumbnailUrl { get; set; }
    public string? Country { get; set; }
    public DateTime PublishedAt { get; set; }

    /// <summary>Playlist "Uploads" del canal (de aquí salen todos sus videos).</summary>
    public string? UploadsPlaylistId { get; set; }

    public long SubscriberCount { get; set; }
    public long ViewCount { get; set; }
    public long VideoCount { get; set; }

    /// <summary>true = es tu canal; false = competidor/referencia.</summary>
    public bool IsOwned { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastSyncedAt { get; set; }

    public ICollection<Video> Videos { get; set; } = new List<Video>();
    public ICollection<ChannelStatsSnapshot> Snapshots { get; set; } = new List<ChannelStatsSnapshot>();
    public ICollection<ContentRecommendation> Recommendations { get; set; } = new List<ContentRecommendation>();
}