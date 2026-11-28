using Microsoft.AspNetCore.Mvc;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Services;

namespace YouTubeStats.Api.Controllers;

/// <summary>Crecimiento calculado con las fotos (snapshots) de cada sincronización.</summary>
[ApiController]
[Route("api/channels/{channelId:int}")]
public class GrowthController(IGrowthService growth) : ControllerBase
{
    /// <summary>Suscriptores, vistas y videos del canal en cada sincronización de los últimos días.</summary>
    [HttpGet("history")]
    public async Task<ActionResult<ChannelHistoryDto>> History(
        int channelId, [FromQuery] int days = 90, CancellationToken ct = default)
    {
        var dto = await growth.GetChannelHistoryAsync(channelId, Math.Clamp(days, 1, 3650), ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    /// <summary>Videos que más vistas ganaron en los últimos windowDays días.</summary>
    [HttpGet("videos/growing")]
    public async Task<ActionResult<MomentumReportDto>> Growing(
        int channelId, [FromQuery] int windowDays = 7, [FromQuery] int take = 20, CancellationToken ct = default)
    {
        var dto = await growth.GetGrowingAsync(channelId, Math.Clamp(windowDays, 1, 90), Math.Clamp(take, 1, 200), ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    /// <summary>Videos "muertos": con más de minAgeDays días y menos de maxViewsPerDay vistas al día en la ventana.</summary>
    [HttpGet("videos/dead")]
    public async Task<ActionResult<MomentumReportDto>> Dead(
        int channelId, [FromQuery] int windowDays = 14, [FromQuery] int minAgeDays = 30,
        [FromQuery] double maxViewsPerDay = 1, [FromQuery] int take = 100, CancellationToken ct = default)
    {
        var dto = await growth.GetDeadAsync(
            channelId, Math.Clamp(windowDays, 1, 90), Math.Clamp(minAgeDays, 0, 3650),
            Math.Clamp(maxViewsPerDay, 0, 100_000), Math.Clamp(take, 1, 500), ct);
        return dto is null ? NotFound() : Ok(dto);
    }
}