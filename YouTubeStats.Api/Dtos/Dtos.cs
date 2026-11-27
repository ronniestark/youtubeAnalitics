using System.ComponentModel.DataAnnotations;
using YouTubeStats.Api.Models;

namespace YouTubeStats.Api.Dtos;

// ---------- Entradas (requests) ----------

public record SyncChannelRequest(
    [Required] string IdOrHandle,   // "@micanal" o "UCxxxx"
    bool IsOwned = true,
    int? MaxVideos = null);

public record SyncViralShortsRequest(
    string? Query = null,           // tema/nicho, ej. "recetas rápidas". Vacío = general
    string? RegionCode = "MX",      // ISO 3166-1 alpha-2: MX, ES, CO, AR, US...
    [Range(1, 90)] int DaysBack = 7,
    [Range(1, 200)] int MaxResults = 50);

// ---------- Salidas (responses) ----------

public record ChannelDto(
    int Id, string YouTubeChannelId, string Title, string? Handle, string? ThumbnailUrl,
    long SubscriberCount, long ViewCount, long VideoCount, bool IsOwned, DateTime? LastSyncedAt)
{
    public static ChannelDto From(Channel c) => new(
        c.Id, c.YouTubeChannelId, c.Title, c.Handle, c.ThumbnailUrl,
        c.SubscriberCount, c.ViewCount, c.VideoCount, c.IsOwned, c.LastSyncedAt);
}

public record VideoDto(
    int Id, string YouTubeVideoId, string Title, string ChannelTitle, DateTime PublishedAt,
    int DurationSeconds, bool IsShort, long ViewCount, long LikeCount, long CommentCount,
    double EngagementRate, double ViewsPerDay, List<string> Tags, string? ThumbnailUrl)
{
    public string Url => IsShort
        ? $"https://www.youtube.com/shorts/{YouTubeVideoId}"
        : $"https://www.youtube.com/watch?v={YouTubeVideoId}";

    public static VideoDto From(Video v) => new(
        v.Id, v.YouTubeVideoId, v.Title, v.ChannelTitle, v.PublishedAt,
        v.DurationSeconds, v.IsShort, v.ViewCount, v.LikeCount, v.CommentCount,
        v.EngagementRate, v.ViewsPerDay, v.Tags, v.ThumbnailUrl);
}

public record SyncResultDto(ChannelDto Channel, int VideosFetched, int VideosCreated, int VideosUpdated);

public record FormatStatsDto(int Count, long TotalViews, double AvgViews, double AvgEngagementRate, double AvgDurationSeconds);

public record PublishSlotDto(string DayOfWeek, int HourUtc, int Videos, double AvgViews);

public record ChannelSummaryDto(
    ChannelDto Channel,
    FormatStatsDto Shorts,
    FormatStatsDto LongVideos,
    List<VideoDto> TopShorts,
    List<VideoDto> TopLongVideos,
    List<PublishSlotDto> BestPublishSlots,
    List<KeywordStatDto> TopKeywords,
    long? SubscribersGainedSinceFirstSnapshot);

public record KeywordStatDto(string Keyword, int Videos, double AvgViews);

public record RecommendationDto(int Id, string Type, string Title, string Detail, string? BasedOn, DateTime CreatedAt)
{
    public static RecommendationDto From(ContentRecommendation r) =>
        new(r.Id, r.Type.ToString(), r.Title, r.Detail, r.BasedOn, r.CreatedAt);
}