using Microsoft.AspNetCore.Mvc;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Services;
using YouTubeStats.Api.Services.YouTube;

namespace YouTubeStats.Api.Controllers;

[ApiController]
[Route("api/system")]
public class SystemController(SnapshotStatus snapshots, IYouTubeOAuthService oauth) : ControllerBase
{
    /// <summary>Estado de la sincronización automática y de la conexión con YouTube Analytics.</summary>
    [HttpGet("status")]
    public async Task<ActionResult<SystemStatusDto>> Status(CancellationToken ct)
    {
        var auth = await oauth.GetStatusAsync(ct);
        return Ok(new SystemStatusDto(DateTime.UtcNow, snapshots.Current, auth.Configured, auth.Connected));
    }
}