namespace YouTubeStats.Api.Services.YouTube;

/// <summary>Cliente de bajo nivel para YouTube Data API v3 (solo lectura, con API key).</summary>
public interface IYouTubeApiService
{
    /// <summary>Acepta un id "UC..." o un handle "@micanal".</summary>
    Task<YtChannel?> GetChannelAsync(string idOrHandle, CancellationToken ct = default);

    /// <summary>Ids de los videos subidos (playlist Uploads), del más nuevo al más viejo.</summary>
    Task<List<string>> GetUploadedVideoIdsAsync(string uploadsPlaylistId, int max, CancellationToken ct = default);

    /// <summary>Detalles + estadísticas de videos (en lotes de 50 por llamada).</summary>
    Task<List<YtVideo>> GetVideosAsync(IEnumerable<string> videoIds, CancellationToken ct = default);

    /// <summary>
    /// Busca videos cortos (menos de 4 min según YouTube) ordenados por vistas.
    /// ¡Cuesta 100 unidades de cuota por página!
    /// </summary>
    Task<List<string>> SearchPopularShortVideoIdsAsync(
        string? query, string? regionCode, DateTime publishedAfter, int max, CancellationToken ct = default);
}