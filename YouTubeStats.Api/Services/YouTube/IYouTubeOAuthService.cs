using YouTubeStats.Api.Dtos;

namespace YouTubeStats.Api.Services.YouTube;

/// <summary>Conexión OAuth 2.0 con tu cuenta de Google para leer YouTube Analytics.</summary>
public interface IYouTubeOAuthService
{
    /// <summary>true si hay ClientId y ClientSecret configurados.</summary>
    bool IsConfigured { get; }

    /// <summary>URL de la pantalla de permisos de Google. <paramref name="returnPath"/> es la página del front a la que se vuelve.</summary>
    string BuildAuthorizationUrl(string returnPath);

    /// <summary>Cambia el "code" que manda Google por los tokens y los guarda cifrados. Devuelve la página del front a la que volver.</summary>
    Task<string> HandleCallbackAsync(string code, string state, CancellationToken ct = default);

    /// <summary>Access token válido (lo renueva con el refresh token si caducó).</summary>
    Task<string> GetAccessTokenAsync(CancellationToken ct = default);

    Task<YouTubeAuthStatusDto> GetStatusAsync(CancellationToken ct = default);

    /// <summary>Revoca el permiso en Google y borra los tokens.</summary>
    Task DisconnectAsync(CancellationToken ct = default);
}