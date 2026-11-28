using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YouTubeStats.Api.Data;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Services;

namespace YouTubeStats.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChannelsController(
    AppDbContext db,
    IChannelSyncService syncService,
    IAnalyticsService analytics) : ControllerBase
{
    /// <summary>Trae (o actualiza) un canal y sus videos desde YouTube.</summary>
    /// <remarks>Ejemplo: { "idOrHandle": "@micanal", "isOwned": true, "maxVideos": 200 }</remarks>
    [HttpPost("sync")]
    public async Task<ActionResult<SyncResultDto>> Sync(SyncChannelRequest request, CancellationToken ct)
        => Ok(await syncService.SyncChannelAsync(request, ct));

    /// <summary>Canales guardados.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ChannelDto>>> GetAll(CancellationToken ct)
    {
        var channels = await db.Channels.AsNoTracking().OrderByDescending(c => c.IsOwned).ThenBy(c => c.Title).ToListAsync(ct);
        return Ok(channels.Select(ChannelDto.From));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ChannelDto>> GetById(int id, CancellationToken ct)
    {
        var channel = await db.Channels.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        return channel is null ? NotFound() : Ok(ChannelDto.From(channel));
    }

    /// <summary>Resumen de estadísticas: Shorts vs largos, top videos, mejores horarios, palabras clave.</summary>
    [HttpGet("{id:int}/summary")]
    public async Task<ActionResult<ChannelSummaryDto>> Summary(int id, [FromQuery] int daysBack = 90, CancellationToken ct = default)
    {
        var summary = await analytics.GetChannelSummaryAsync(id, Math.Clamp(daysBack, 1, 3650), ct);
        return summary is null ? NotFound() : Ok(summary);
    }

    /// <summary>
    /// Videos del canal. orderBy: views | likes | comments | recent | engagement | viewsPerDay.
    /// direction: desc (de más a menos) | asc (de menos a más). minAgeDays: ignora los videos más nuevos que eso.
    /// </summary>
    /// <remarks>Menos vistos: /api/channels/1/videos?orderBy=views&amp;direction=asc&amp;minAgeDays=7</remarks>
    [HttpGet("{id:int}/videos")]
    public async Task<ActionResult<List<VideoDto>>> Videos(
        int id, [FromQuery] bool? onlyShorts = null, [FromQuery] string orderBy = "views",
        [FromQuery] string direction = "desc", [FromQuery] int minAgeDays = 0,
        [FromQuery] int take = 50, CancellationToken ct = default)
        => Ok(await analytics.GetVideosAsync(
            id, onlyShorts, orderBy, direction, Math.Clamp(minAgeDays, 0, 3650), Math.Clamp(take, 1, 500), ct));

    /// <summary>Tus Shorts más vistos.</summary>
    [HttpGet("{id:int}/shorts/top")]
    public async Task<ActionResult<List<VideoDto>>> TopShorts(
        int id, [FromQuery] int daysBack = 365, [FromQuery] int take = 10, CancellationToken ct = default)
        => Ok(await analytics.GetTopShortsAsync(id, Math.Clamp(daysBack, 1, 3650), Math.Clamp(take, 1, 100), ct));
}