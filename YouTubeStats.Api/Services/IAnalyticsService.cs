using YouTubeStats.Api.Dtos;

namespace YouTubeStats.Api.Services;

public interface IAnalyticsService
{
    Task<ChannelSummaryDto?> GetChannelSummaryAsync(int channelId, int daysBack, CancellationToken ct = default);

    Task<List<VideoDto>> GetVideosAsync(int channelId, bool? onlyShorts, string orderBy, int take, CancellationToken ct = default);

    Task<List<VideoDto>> GetTopShortsAsync(int channelId, int daysBack, int take, CancellationToken ct = default);
}