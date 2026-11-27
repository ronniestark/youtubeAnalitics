using Microsoft.AspNetCore.Mvc;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Services;

namespace YouTubeStats.Api.Controllers;

[ApiController]
[Route("api/shorts")]
public class ShortsController(IViralShortsService viralShorts) : ControllerBase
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
}