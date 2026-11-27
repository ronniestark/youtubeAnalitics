using YouTubeStats.Api.Dtos;

namespace YouTubeStats.Api.Services;

public interface IViralShortsService
{
    /// <summary>Busca en YouTube los Shorts más vistos recientes (por tema/país) y los guarda.</summary>
    Task<List<VideoDto>> SyncViralShortsAsync(SyncViralShortsRequest request, CancellationToken ct = default);

    /// <summary>Shorts virales ya guardados en la BD.</summary>
    Task<List<VideoDto>> GetViralShortsAsync(int daysBack, int take, CancellationToken ct = default);
}