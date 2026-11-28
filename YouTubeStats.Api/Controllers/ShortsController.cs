using Microsoft.AspNetCore.Mvc;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Services;

namespace YouTubeStats.Api.Controllers;

[ApiController]
[Route("api/shorts")]
public class ShortsController(IViralShortsService viralShorts, ITrendsService trends) : ControllerBase
{
    /// <summary>
    /// Busca en YouTube los Shorts más vistos recientes y los guarda.
    /// Cuesta ~100 unidades de cuota por cada 50 resultados.
    /// </summary>
    /// <remarks>Ejemplo: { "query": "recetas fáciles", "regionCode": "MX", "daysBack": 7, "maxResults": 50 }</remarks>
    [HttpPost("viral/sync")]
    public async Task<ActionResult<List<VideoDto>>> SyncViral(SyncViralShortsRequest request, CancellationToken ct)
        => Ok(await viralShorts.SyncViralShortsAsync(request, ct));

    /// <summary>Shorts virales ya guardados (no gasta cuota).</summary>
    [HttpGet("viral")]
    public async Task<ActionResult<List<VideoDto>>> GetViral(
        [FromQuery] int daysBack = 14, [FromQuery] int take = 25, CancellationToken ct = default)
        => Ok(await viralShorts.GetViralShortsAsync(Math.Clamp(daysBack, 1, 365), Math.Clamp(take, 1, 200), ct));

    /// <summary>
    /// Tendencias de los Shorts virales guardados (no gasta cuota): los que suben más rápido,
    /// hashtags, palabras clave, duración y hora de publicación. query/regionCode filtran por la búsqueda que los trajo.
    /// </summary>
    [HttpGet("trends")]
    public async Task<ActionResult<ShortsTrendsDto>> Trends(
        [FromQuery] string? query = null, [FromQuery] string? regionCode = null,
        [FromQuery] int daysBack = 7, [FromQuery] int take = 24, CancellationToken ct = default)
        => Ok(await trends.GetShortsTrendsAsync(query, regionCode, Math.Clamp(daysBack, 1, 90), Math.Clamp(take, 1, 100), ct));

    /// <summary>Búsquedas de Shorts virales que ya hiciste (tema + país).</summary>
    [HttpGet("searches")]
    public async Task<ActionResult<List<ViralSearchDto>>> Searches([FromQuery] int take = 10, CancellationToken ct = default)
        => Ok(await trends.GetRecentSearchesAsync(Math.Clamp(take, 1, 50), ct));
}