namespace YouTubeStats.Api.Dtos;

// ---------- Tendencias en Shorts (sobre los Shorts virales guardados) ----------

public record TrendingShortDto(VideoDto Video, double ViewsPerHour, double HoursSincePublished, string? DiscoveryQuery);

public record HashtagStatDto(string Hashtag, int Shorts, double AvgViews);

public record DurationBucketDto(string Label, int MinSeconds, int MaxSeconds, int Shorts, double AvgViews, double MedianViews);

public record HourStatDto(int HourUtc, int Shorts, double AvgViews);

public record TrendChannelDto(string ChannelTitle, string YouTubeChannelId, int Shorts, long TotalViews);

public record ShortsTrendsDto(
    string? Query,
    string? RegionCode,
    int DaysBack,
    int ShortsAnalyzed,
    double MedianViews,
    double AvgEngagementRate,
    DateTime? LastSearchAt,
    List<TrendingShortDto> Shorts,          // ordenados por vistas por hora (los que suben más rápido)
    List<HashtagStatDto> Hashtags,
    List<KeywordStatDto> Keywords,
    List<DurationBucketDto> Durations,
    List<HourStatDto> PublishHours,
    List<TrendChannelDto> TopChannels);

/// <summary>Una búsqueda de Shorts virales que ya hiciste.</summary>
public record ViralSearchDto(string? Query, string? RegionCode, int Shorts, DateTime LastSearchAt);