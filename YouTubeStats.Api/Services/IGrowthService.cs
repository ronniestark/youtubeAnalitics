using YouTubeStats.Api.Dtos;

namespace YouTubeStats.Api.Services;

public interface IGrowthService
{
    /// <summary>Suscriptores, vistas y videos del canal en cada sincronización.</summary>
    Task<ChannelHistoryDto?> GetChannelHistoryAsync(int channelId, int days, CancellationToken ct = default);

    /// <summary>Videos que más vistas ganaron en los últimos <paramref name="windowDays"/> días.</summary>
    Task<MomentumReportDto?> GetGrowingAsync(int channelId, int windowDays, int take, CancellationToken ct = default);

    /// <summary>Videos con más de <paramref name="minAgeDays"/> días que ganan menos de <paramref name="maxViewsPerDay"/> vistas al día.</summary>
    Task<MomentumReportDto?> GetDeadAsync(int channelId, int windowDays, int minAgeDays, double maxViewsPerDay, int take, CancellationToken ct = default);

    /// <summary>Un video con su historial de vistas y cómo le va frente a los demás del canal.</summary>
    Task<VideoDetailDto?> GetVideoDetailAsync(int videoId, CancellationToken ct = default);
}