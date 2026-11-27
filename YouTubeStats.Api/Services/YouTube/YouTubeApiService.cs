using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using YouTubeStats.Api.Options;

namespace YouTubeStats.Api.Services.YouTube;

/// <summary>
/// Implementación con HttpClient directo a la API REST.
/// Cuota diaria gratis: 10.000 unidades. Costos: channels/videos/playlistItems = 1, search = 100.
/// </summary>
public class YouTubeApiService(HttpClient http, IOptions<YouTubeOptions> options, ILogger<YouTubeApiService> logger)
    : IYouTubeApiService
{
    private readonly YouTubeOptions _opt = options.Value;

    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    public async Task<YtChannel?> GetChannelAsync(string idOrHandle, CancellationToken ct = default)
    {
        idOrHandle = idOrHandle.Trim();
        var filter = idOrHandle.StartsWith("UC") && idOrHandle.Length == 24
            ? $"id={Uri.EscapeDataString(idOrHandle)}"
            : $"forHandle={Uri.EscapeDataString(idOrHandle.StartsWith('@') ? idOrHandle : "@" + idOrHandle)}";

        var res = await GetAsync<YtListResponse<YtChannel>>(
            $"channels?part=snippet,statistics,contentDetails&{filter}", ct);
        return res.Items.FirstOrDefault();
    }

    public async Task<List<string>> GetUploadedVideoIdsAsync(string uploadsPlaylistId, int max, CancellationToken ct = default)
    {
        var ids = new List<string>();
        string? pageToken = null;

        do
        {
            var url = $"playlistItems?part=contentDetails&maxResults=50&playlistId={Uri.EscapeDataString(uploadsPlaylistId)}";
            if (pageToken is not null) url += $"&pageToken={pageToken}";

            var res = await GetAsync<YtListResponse<YtPlaylistItem>>(url, ct);
            ids.AddRange(res.Items.Select(i => i.ContentDetails.VideoId));
            pageToken = res.NextPageToken;
        } while (pageToken is not null && ids.Count < max);

        return ids.Take(max).ToList();
    }

    public async Task<List<YtVideo>> GetVideosAsync(IEnumerable<string> videoIds, CancellationToken ct = default)
    {
        var result = new List<YtVideo>();
        foreach (var chunk in videoIds.Distinct().Chunk(50))
        {
            var res = await GetAsync<YtListResponse<YtVideo>>(
                $"videos?part=snippet,statistics,contentDetails&id={string.Join(',', chunk)}", ct);
            result.AddRange(res.Items);
        }
        return result;
    }

    public async Task<List<string>> SearchPopularShortVideoIdsAsync(
        string? query, string? regionCode, DateTime publishedAfter, int max, CancellationToken ct = default)
    {
        var ids = new List<string>();
        string? pageToken = null;

        do
        {
            var url = "search?part=id&type=video&videoDuration=short&order=viewCount&maxResults=50"
                      + $"&publishedAfter={publishedAfter.ToUniversalTime():yyyy-MM-ddTHH:mm:ssZ}";
            if (!string.IsNullOrWhiteSpace(query)) url += $"&q={Uri.EscapeDataString(query)}";
            if (!string.IsNullOrWhiteSpace(regionCode)) url += $"&regionCode={Uri.EscapeDataString(regionCode)}";
            if (pageToken is not null) url += $"&pageToken={pageToken}";

            var res = await GetAsync<YtListResponse<YtSearchResult>>(url, ct);
            ids.AddRange(res.Items.Select(i => i.Id.VideoId).OfType<string>());
            pageToken = res.NextPageToken;
        } while (pageToken is not null && ids.Count < max);

        return ids.Take(max).ToList();
    }

    // ---------- helper ----------
    private async Task<T> GetAsync<T>(string relativeUrl, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_opt.ApiKey))
            throw new InvalidOperationException(
                "Falta YouTube:ApiKey. Configúrala con: dotnet user-secrets set \"YouTube:ApiKey\" \"TU_KEY\"");

        var url = $"{relativeUrl}&key={_opt.ApiKey}";
        using var response = await http.GetAsync(url, ct);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            logger.LogWarning("YouTube API {Status}: {Body}", (int)response.StatusCode, body);

            throw response.StatusCode switch
            {
                HttpStatusCode.Forbidden => new YouTubeApiException("YouTube rechazó la petición (403): cuota agotada o API key inválida/restringida.", body),
                HttpStatusCode.BadRequest => new YouTubeApiException("Petición inválida a YouTube (400).", body),
                _ => new YouTubeApiException($"Error de YouTube ({(int)response.StatusCode}).", body)
            };
        }

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        return (await JsonSerializer.DeserializeAsync<T>(stream, JsonOpts, ct))!;
    }
}

public class YouTubeApiException(string message, string? responseBody = null) : Exception(message)
{
    public string? ResponseBody { get; } = responseBody;
}