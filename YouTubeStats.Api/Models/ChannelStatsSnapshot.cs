namespace YouTubeStats.Api.Models;

/// <summary>Foto de las estadísticas del canal (para gráficas de crecimiento).</summary>
public class ChannelStatsSnapshot
{
    public long Id { get; set; }
    public int ChannelId { get; set; }
    public Channel Channel { get; set; } = null!;

    public DateTime CapturedAt { get; set; } = DateTime.UtcNow;
    public long SubscriberCount { get; set; }
    public long ViewCount { get; set; }
    public long VideoCount { get; set; }
}