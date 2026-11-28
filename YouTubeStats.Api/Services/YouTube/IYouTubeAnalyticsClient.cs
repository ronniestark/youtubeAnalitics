namespace YouTubeStats.Api.Services.YouTube;

/// <summary>Cliente de bajo nivel para YouTube Analytics API v2 (reports.query) con OAuth.</summary>
public interface IYouTubeAnalyticsClient
{
    /// <summary>Consulta un informe de TU canal (ids=channel==MINE).</summary>
    Task<AnalyticsReport> QueryAsync(AnalyticsQuery query, CancellationToken ct = default);
}