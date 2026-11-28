using YouTubeStats.Api.Dtos;

namespace YouTubeStats.Api.Services;

public interface IAudienceService
{
    /// <summary>Suscriptores ganados y perdidos por cada video entre dos fechas (YouTube Analytics, requiere OAuth).</summary>
    Task<SubscribersReportDto> GetSubscribersByVideoAsync(int channelId, DateOnly from, DateOnly to, CancellationToken ct = default);
}