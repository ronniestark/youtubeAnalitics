using YouTubeStats.Api.Dtos;

namespace YouTubeStats.Api.Services;

public interface ITrendsService
{
    /// <summary>Analiza los Shorts virales guardados (no gasta cuota). Filtra por la búsqueda que los encontró.</summary>
    Task<ShortsTrendsDto> GetShortsTrendsAsync(string? query, string? regionCode, int daysBack, int take, CancellationToken ct = default);

    /// <summary>Búsquedas de Shorts virales ya hechas (tema + país), de la más reciente a la más vieja.</summary>
    Task<List<ViralSearchDto>> GetRecentSearchesAsync(int take, CancellationToken ct = default);
}