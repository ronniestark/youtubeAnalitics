namespace YouTubeStats.Api.Models;

/// <summary>
/// Foto de las estadísticas de un video en un momento dado.
/// Guardando una por sincronización puedes ver la velocidad de crecimiento.
/// </summary>
public class VideoStatsSnapshot
{
    public long Id { get; set; }
    public int VideoId { get; set; }
    public Video Video { get; set; } = null!;

    public DateTime CapturedAt { get; set; } = DateTime.UtcNow;
    public long ViewCount { get; set; }
    public long LikeCount { get; set; }
    public long CommentCount { get; set; }
}