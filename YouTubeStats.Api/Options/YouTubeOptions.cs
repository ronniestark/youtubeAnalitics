namespace YouTubeStats.Api.Options;

/// <summary>
/// Configuración de YouTube Data API v3. Se lee de la sección "YouTube"
/// de appsettings.json + user-secrets (la ApiKey NUNCA va en appsettings).
/// </summary>
public class YouTubeOptions
{
    public const string SectionName = "YouTube";

    public string ApiKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://www.googleapis.com/youtube/v3/";

    /// <summary>
    /// La API no dice si un video es Short. Usamos la duración:
    /// desde oct-2024 los Shorts pueden durar hasta 3 minutos (180 s).
    /// </summary>
    public int ShortMaxDurationSeconds { get; set; } = 180;

    /// <summary>Límite de videos a traer por sincronización (cuida la cuota).</summary>
    public int MaxVideosPerSync { get; set; } = 200;
}