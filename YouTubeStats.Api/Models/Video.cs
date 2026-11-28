namespace YouTubeStats.Api.Models;

public enum VideoSource
{
    /// <summary>Video de un canal registrado (el tuyo o un competidor).</summary>
    Channel = 0,
    /// <summary>Short viral encontrado con la búsqueda global.</summary>
    ViralSearch = 1
}

public class Video
{
    public int Id { get; set; }

    /// <summary>Id de YouTube, ej. "dQw4w9WgXcQ".</summary>
    public string YouTubeVideoId { get; set; } = string.Empty;

    /// <summary>FK opcional: los Shorts virales de otros canales no tienen Channel registrado.</summary>
    public int? ChannelId { get; set; }
    public Channel? Channel { get; set; }

    public string YouTubeChannelId { get; set; } = string.Empty;
    public string ChannelTitle { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime PublishedAt { get; set; }

    public int DurationSeconds { get; set; }
    public bool IsShort { get; set; }

    public long ViewCount { get; set; }
    public long LikeCount { get; set; }
    public long CommentCount { get; set; }

    /// <summary>Se guarda como columna JSON (colección primitiva de EF Core).</summary>
    public List<string> Tags { get; set; } = new();

    public string? CategoryId { get; set; }
    public string? ThumbnailUrl { get; set; }
    public string? DefaultLanguage { get; set; }

    public VideoSource Source { get; set; } = VideoSource.Channel;

    /// <summary>Tema de la búsqueda de Shorts virales que encontró este video (null = búsqueda general).</summary>
    public string? DiscoveryQuery { get; set; }

    /// <summary>País de esa búsqueda (MX, ES, US...).</summary>
    public string? DiscoveryRegion { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastSyncedAt { get; set; } = DateTime.UtcNow;

    public ICollection<VideoStatsSnapshot> Snapshots { get; set; } = new List<VideoStatsSnapshot>();

    // ---- Métricas calculadas (no se guardan en la BD) ----

    /// <summary>(likes + comentarios) / vistas * 100.</summary>
    public double EngagementRate =>
        ViewCount == 0 ? 0 : Math.Round((LikeCount + CommentCount) * 100.0 / ViewCount, 2);

    /// <summary>Vistas promedio por día desde que se publicó.</summary>
    public double ViewsPerDay
    {
        get
        {
            var days = Math.Max((DateTime.UtcNow - PublishedAt).TotalDays, 1);
            return Math.Round(ViewCount / days, 1);
        }
    }
}