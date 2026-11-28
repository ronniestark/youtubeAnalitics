using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Options;
using YouTubeStats.Api.Services.YouTube;

namespace YouTubeStats.Api.Controllers;

/// <summary>
/// Conectar tu cuenta de YouTube (OAuth). El front NO llama a login con fetch:
/// navega a esa URL (window.location) porque hay que pasar por la pantalla de Google.
/// </summary>
[ApiController]
[Route("api/auth/youtube")]
public class YouTubeAuthController(
    IYouTubeOAuthService oauth,
    IOptions<GoogleOAuthOptions> options,
    ILogger<YouTubeAuthController> logger) : ControllerBase
{
    /// <summary>¿Está configurado OAuth y hay una cuenta conectada?</summary>
    [HttpGet("status")]
    public async Task<ActionResult<YouTubeAuthStatusDto>> Status(CancellationToken ct)
        => Ok(await oauth.GetStatusAsync(ct));

    /// <summary>Redirige a la pantalla de permisos de Google. returnUrl = página del front a la que volver.</summary>
    [HttpGet("login")]
    public IActionResult Login([FromQuery] string? returnUrl = null)
    {
        if (!oauth.IsConfigured)
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Falta configurar OAuth",
                detail: "Guarda GoogleOAuth:ClientId y GoogleOAuth:ClientSecret con dotnet user-secrets y reinicia la API.");

        return Redirect(oauth.BuildAuthorizationUrl(SafeReturnPath(returnUrl)));
    }

    /// <summary>Google vuelve aquí con ?code=...&amp;state=... (o ?error=access_denied si cancelaste).</summary>
    [HttpGet("callback")]
    public async Task<IActionResult> Callback(
        [FromQuery] string? code, [FromQuery] string? state, [FromQuery] string? error, CancellationToken ct)
    {
        var front = options.Value.FrontendUrl.TrimEnd('/');

        if (!string.IsNullOrEmpty(error) || string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state))
            return Redirect($"{front}/suscriptores?youtube=error&reason={Uri.EscapeDataString(error ?? "Google no envió el código")}");

        try
        {
            var returnPath = await oauth.HandleCallbackAsync(code, state, ct);
            var separator = returnPath.Contains('?') ? '&' : '?';
            return Redirect($"{front}{returnPath}{separator}youtube=connected");
        }
        catch (Exception ex) when (ex is YouTubeApiException or YouTubeAuthRequiredException
                                       or InvalidOperationException or HttpRequestException)
        {
            logger.LogWarning(ex, "Falló la conexión con YouTube");
            return Redirect($"{front}/suscriptores?youtube=error&reason={Uri.EscapeDataString(ex.Message)}");
        }
    }

    /// <summary>Quita el permiso (también lo revoca en Google).</summary>
    [HttpPost("disconnect")]
    public async Task<IActionResult> Disconnect(CancellationToken ct)
    {
        await oauth.DisconnectAsync(ct);
        return NoContent();
    }

    /// <summary>Solo rutas internas del front ("/algo"); evita redirecciones a otras webs.</summary>
    private static string SafeReturnPath(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && returnUrl.StartsWith('/') && !returnUrl.StartsWith("//") && !returnUrl.Contains('\\')
            ? returnUrl
            : "/suscriptores";
}