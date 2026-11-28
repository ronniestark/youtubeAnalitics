using Microsoft.AspNetCore.Mvc;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Services;

namespace YouTubeStats.Api.Controllers;

[ApiController]
[Route("api/videos")]
public class VideosController(IGrowthService growth) : ControllerBase
{
    /// <summary>Un video con su historial de vistas y su puesto frente a los demás del mismo formato.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VideoDetailDto>> Get(int id, CancellationToken ct)
    {
        var dto = await growth.GetVideoDetailAsync(id, ct);
        return dto is null ? NotFound() : Ok(dto);
    }
}