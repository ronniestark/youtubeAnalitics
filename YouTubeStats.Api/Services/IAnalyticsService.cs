using YouTubeStats.Api.Dtos;

namespace YouTubeStats.Api.Services;

public interface IAnalyticsService
{
    Task<ChannelSummaryDto?> GetChannelSummaryAsync(int channelId, int daysBack, CancellationToken ct = default);

    /// <summary>
    /// Videos del canal ordenados. orderBy: views | likes | comments | recent | engagement | viewsPerDay;
    /// direction: desc | asc. minAgeDays deja fuera los videos demasiado nuevos (útil para "menos vistos").
    /// </summary>
    Task<List<VideoDto>> GetVideosAsync(
        int channelId, bool? onlyShorts, string orderBy, string direction, int minAgeDays, int take, CancellationToken ct = default);

    Task<List<VideoDto>> GetTopShortsAsync(int channelId, int daysBack, int take, CancellationToken ct = default);
}