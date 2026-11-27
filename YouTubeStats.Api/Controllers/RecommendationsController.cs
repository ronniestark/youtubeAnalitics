using Microsoft.AspNetCore.Mvc;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Services;

namespace YouTubeStats.Api.Controllers;

[ApiController]
[Route("api/channels/{channelId:int}/recommendations")]
public class RecommendationsController(IRecommendationService recommendations) : ControllerBase
{
    /// <summary>Genera consejos e ideas nuevas comparando tu canal con lo viral.</summary>
    [HttpPost("generate")]
    public async Task<ActionResult<List<RecommendationDto>>> Generate(int channelId, CancellationToken ct)
        => Ok(await recommendations.GenerateAsync(channelId, ct));

    /// <summary>Historial de recomendaciones.</summary>
    [HttpGet]
    public async Task<ActionResult<List<RecommendationDto>>> History(int channelId, [FromQuery] int take = 50, CancellationToken ct = default)
        => Ok(await recommendations.GetHistoryAsync(channelId, Math.Clamp(take, 1, 500), ct));
}