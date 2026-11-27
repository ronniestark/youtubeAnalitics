using YouTubeStats.Api.Dtos;

namespace YouTubeStats.Api.Services;

public interface IRecommendationService
{
    /// <summary>Analiza tu canal + los Shorts virales guardados y genera consejos e ideas (y los guarda).</summary>
    Task<List<RecommendationDto>> GenerateAsync(int channelId, CancellationToken ct = default);

    /// <summary>Historial de recomendaciones generadas.</summary>
    Task<List<RecommendationDto>> GetHistoryAsync(int channelId, int take, CancellationToken ct = default);
}