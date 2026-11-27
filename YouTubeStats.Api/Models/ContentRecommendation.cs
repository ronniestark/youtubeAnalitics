namespace YouTubeStats.Api.Models;

public enum RecommendationType
{
    Consejo = 0,       // algo que mejorar (horario, duración, títulos...)
    IdeaContenido = 1, // idea concreta de video/Short
    Tendencia = 2      // patrón detectado en lo viral
}

/// <summary>Historial de consejos e ideas generados para un canal.</summary>
public class ContentRecommendation
{
    public int Id { get; set; }
    public int ChannelId { get; set; }
    public Channel Channel { get; set; } = null!;

    public RecommendationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;

    /// <summary>En qué datos se basa (ej. "Top 10 Shorts de los últimos 90 días").</summary>
    public string? BasedOn { get; set; }

    /// <summary>Todos los consejos de una misma generación comparten este Id.</summary>
    public Guid BatchId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}