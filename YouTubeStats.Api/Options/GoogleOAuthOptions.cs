namespace YouTubeStats.Api.Options;

/// <summary>
/// Cliente OAuth de Google Cloud (tipo "Aplicación web") para YouTube Analytics API.
/// ClientId y ClientSecret van en user-secrets, NUNCA en appsettings.json.
/// Se lee de la sección "GoogleOAuth".
/// </summary>
public class GoogleOAuthOptions
{
    public const string SectionName = "GoogleOAuth";

    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>Tiene que coincidir letra por letra con un "URI de redireccionamiento autorizado" del cliente OAuth.</summary>
    public string RedirectUri { get; set; } = "https://localhost:7034/api/auth/youtube/callback";

    /// <summary>A dónde vuelve el navegador después de conectar (tu app de Angular).</summary>
    public string FrontendUrl { get; set; } = "http://localhost:4200";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}