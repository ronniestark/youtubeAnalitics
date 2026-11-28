namespace YouTubeStats.Api.Models;

/// <summary>
/// Permiso OAuth para YouTube Analytics. Esta app guarda una sola cuenta conectada.
/// Los tokens se guardan cifrados con ASP.NET Core Data Protection: aunque alguien
/// copie la base de datos, no puede usarlos.
/// </summary>
public class YouTubeAuthToken
{
    public int Id { get; set; }

    /// <summary>Canal que dio el permiso (el de la cuenta de Google con la que entraste).</summary>
    public string YouTubeChannelId { get; set; } = string.Empty;
    public string ChannelTitle { get; set; } = string.Empty;

    /// <summary>Refresh token cifrado. Sirve para pedir access tokens nuevos sin volver a preguntarte.</summary>
    public string ProtectedRefreshToken { get; set; } = string.Empty;

    /// <summary>Access token cifrado (dura 1 hora).</summary>
    public string? ProtectedAccessToken { get; set; }
    public DateTime AccessTokenExpiresAt { get; set; }

    /// <summary>Permisos concedidos, separados por espacios.</summary>
    public string Scopes { get; set; } = string.Empty;

    public DateTime ConnectedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}