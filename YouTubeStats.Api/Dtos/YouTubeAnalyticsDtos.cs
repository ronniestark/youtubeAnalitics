namespace YouTubeStats.Api.Dtos;

// ---------- Conexión OAuth ----------

public record YouTubeAuthStatusDto(
    bool Configured,            // hay ClientId y ClientSecret en user-secrets
    bool Connected,             // ya diste permiso con tu cuenta de Google
    string? ChannelTitle,
    string? YouTubeChannelId,
    int? LocalChannelId,        // Id del canal en esta base de datos, si coincide
    DateTime? ConnectedAt,
    string RedirectUri);        // URI que hay que registrar en Google Cloud (GoogleOAuth:RedirectUri)

// ---------- Suscriptores por video (YouTube Analytics API) ----------

public record VideoSubscribersDto(
    string YouTubeVideoId,
    int? VideoId,               // null si el video no está en la base de datos
    string Title,
    string? ThumbnailUrl,
    bool IsShort,
    DateTime? PublishedAt,
    string Url,
    long Views,
    double WatchTimeMinutes,
    double AverageViewDurationSeconds,
    double AverageViewPercentage,
    long SubscribersGained,
    long SubscribersLost,
    long NetSubscribers,
    double SubscribersPer1000Views);

public record DailySubscribersDto(DateOnly Date, long Views, long SubscribersGained, long SubscribersLost);

public record SubscribersReportDto(
    int ChannelId,
    DateOnly From,
    DateOnly To,
    string ConnectedChannelTitle,
    bool ChannelMatches,        // false = la cuenta conectada no es la de este canal
    long ChannelSubscribersGained,
    long ChannelSubscribersLost,
    long ChannelViews,
    double ChannelWatchTimeMinutes,
    long SubscribersFromVideos, // suma de lo ganado desde la página de cada video
    List<VideoSubscribersDto> Videos,
    List<DailySubscribersDto> Daily);