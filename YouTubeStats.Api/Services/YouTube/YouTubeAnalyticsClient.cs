using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.WebUtilities;

namespace YouTubeStats.Api.Services.YouTube;

/// <summary>
/// GET https://youtubeanalytics.googleapis.com/v2/reports con el access token de OAuth.
/// Ojo: YouTube Analytics tiene 2 o 3 días de retraso; los últimos días pueden salir incompletos.
/// </summary>
public class YouTubeAnalyticsClient(
    HttpClient http,
    IYouTubeOAuthService oauth,
    ILogger<YouTubeAnalyticsClient> logger) : IYouTubeAnalyticsClient
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    public async Task<AnalyticsReport> QueryAsync(AnalyticsQuery query, CancellationToken ct = default)
    {
        var parameters = new Dictionary<string, string?>
        {
            ["ids"] = "channel==MINE",
            ["startDate"] = query.StartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["endDate"] = query.EndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["metrics"] = query.Metrics,
            ["dimensions"] = query.Dimensions,
            ["sort"] = query.Sort,
            ["maxResults"] = query.MaxResults?.ToString(CultureInfo.InvariantCulture),
            ["filters"] = query.Filters
        };
        var url = QueryHelpers.AddQueryString("reports", parameters.Where(p => p.Value is not null));

        var accessToken = await oauth.GetAccessTokenAsync(ct);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("YouTube Analytics {Status}: {Body}", (int)response.StatusCode, body);
            throw response.StatusCode switch
            {
                HttpStatusCode.Unauthorized => new YouTubeAuthRequiredException(
                    "Google rechazó el permiso. Vuelve a conectar tu cuenta de YouTube."),
                HttpStatusCode.Forbidden => new YouTubeApiException(
                    "YouTube Analytics respondió 403. Revisa que \"YouTube Analytics API\" esté habilitada en tu proyecto de Google Cloud y que la cuenta conectada sea la dueña del canal.",
                    body),
                HttpStatusCode.BadRequest => new YouTubeApiException("Consulta inválida a YouTube Analytics (400).", body),
                _ => new YouTubeApiException($"Error de YouTube Analytics ({(int)response.StatusCode}).", body)
            };
        }

        return JsonSerializer.Deserialize<AnalyticsReport>(body, JsonOpts) ?? new AnalyticsReport();
    }
}