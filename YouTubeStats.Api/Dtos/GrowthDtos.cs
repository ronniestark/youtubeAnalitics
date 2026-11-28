namespace YouTubeStats.Api.Dtos;

// ---------- Historial del canal (una fila por sincronización) ----------

public record ChannelHistoryPointDto(
    DateTime CapturedAt, long Subscribers, long Views, long Videos,
    long SubscribersDelta, long ViewsDelta);

public record ChannelHistoryDto(
    int ChannelId,
    int Days,
    int SnapshotCount,
    DateTime? FirstSnapshotAt,
    DateTime? LastSnapshotAt,
    long SubscribersGained,
    long ViewsGained,
    List<ChannelHistoryPointDto> Points);

// ---------- En crecimiento / Muertos ----------

/// <summary>Estado de un video según cómo ganó vistas en la ventana analizada.</summary>
public enum MomentumStatus
{
    /// <summary>Gana vistas más rápido que su promedio histórico.</summary>
    Creciendo,
    Estable,
    /// <summary>Gana menos de la mitad de su promedio histórico.</summary>
    Enfriandose,
    /// <summary>Casi no gana vistas y ya tiene edad para haberlo hecho.</summary>
    Muerto,
    /// <summary>Publicado hace menos de 7 días: aún es pronto para juzgarlo.</summary>
    Nuevo,
    /// <summary>No hay fotos suficientes para medirlo.</summary>
    SinDatos
}

public record VideoMomentumDto(
    VideoDto Video,
    MomentumStatus Status,
    long? ViewsGained,          // null = no hay fotos suficientes
    double? GrowthPercent,      // % sobre las vistas que tenía al empezar la ventana
    double? RecentViewsPerDay,  // ritmo dentro de la ventana
    double LifetimeViewsPerDay, // promedio desde que se publicó
    double? Acceleration,       // RecentViewsPerDay / LifetimeViewsPerDay (2 = va al doble de su promedio)
    DateTime? LastGrowthAt,     // última foto en la que subieron sus vistas
    double? DaysWithoutGrowth,
    List<long> Sparkline);      // vistas en cada foto de la ventana (para la mini gráfica)

public record MomentumReportDto(
    int ChannelId,
    int WindowDays,
    bool HasEnoughHistory,      // false = los datos son una estimación con el promedio histórico
    DateTime? HistoryFrom,
    DateTime? HistoryTo,
    double HistoryHours,
    int Syncs,
    Dictionary<string, int> StatusCounts,
    List<VideoMomentumDto> Items);

// ---------- Detalle de un video ----------

public record VideoHistoryPointDto(DateTime CapturedAt, long Views, long Likes, long Comments);

public record VideoDetailDto(
    VideoDto Video,
    string? Description,
    int? ChannelId,
    int? RankByViews,           // puesto por vistas entre los videos del mismo formato del canal
    int PeerCount,              // cuántos videos del mismo formato (Shorts o largos) hay
    double PeerMedianViews,     // mediana de vistas de ese formato
    double? VsMedian,           // vistas / mediana (2 = el doble de lo normal en tu canal)
    List<VideoHistoryPointDto> History);