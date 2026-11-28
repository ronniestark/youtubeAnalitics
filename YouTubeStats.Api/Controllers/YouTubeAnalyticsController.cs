using Microsoft.AspNetCore.Mvc;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Services;

namespace YouTubeStats.Api.Controllers;

/// <summary>Datos privados de YouTube Analytics (requieren conectar tu cuenta con OAuth).</summary>
[ApiController]
[Route("api/channels/{channelId:int}/analytics")]
public class YouTubeAnalyticsController(IAudienceService audience) : ControllerBase
{
    /// <summary>
    /// Suscriptores ganados y perdidos por video. Usa "days" (últimos N días) o un rango from/to (yyyy-MM-dd).
    /// Responde 401 si todavía no conectaste tu cuenta de YouTube.
    /// </summary>
    [HttpGet("subscribers")]
    public async Task<ActionResult<SubscribersReportDto>> Subscribers(
        int channelId, [FromQuery] int days = 28,
        [FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null, CancellationToken ct = default)
    {
        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = from ?? end.AddDays(-(Math.Clamp(days, 1, 3650) - 1));
        if (start > end) return BadRequest("La fecha 'from' debe ser anterior a 'to'.");

        return Ok(await audience.GetSubscribersByVideoAsync(channelId, start, end, ct));
    }
}