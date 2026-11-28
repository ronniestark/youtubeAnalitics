using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using YouTubeStats.Api.Data;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Models;
using YouTubeStats.Api.Options;

namespace YouTubeStats.Api.Services.YouTube;

/// <summary>
/// OAuth 2.0 de Google con el "flujo de servidor web":
/// 1) GET /api/auth/youtube/login te manda a la pantalla de permisos de Google.
/// 2) Google vuelve a /api/auth/youtube/callback con un "code" de un solo uso.
/// 3) La API cambia ese code por un access token (dura 1 hora) y un refresh token.
/// 4) Cuando el access token caduca, se pide otro con el refresh token, sin volver a preguntarte.
/// </summary>
public class YouTubeOAuthService(
    HttpClient http,
    AppDbContext db,
    IMemoryCache cache,
    IDataProtectionProvider dataProtection,
    IOptions<GoogleOAuthOptions> options,
    ILogger<YouTubeOAuthService> logger) : IYouTubeOAuthService
{
    private const string AnalyticsScope = "https://www.googleapis.com/auth/yt-analytics.readonly";

    /// <summary>Permisos que pedimos: leer YouTube Analytics y saber qué canal autorizó.</summary>
    public static readonly string[] Scopes = [AnalyticsScope, "https://www.googleapis.com/auth/youtube.readonly"];

    private const string AuthorizeEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
    private const string TokenEndpoint = "https://oauth2.googleapis.com/token";
    private const string RevokeEndpoint = "https://oauth2.googleapis.com/revoke";
    private const string MyChannelEndpoint = "https://www.googleapis.com/youtube/v3/channels?part=snippet&mine=true";

    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private readonly GoogleOAuthOptions _opt = options.Value;
    private readonly IDataProtector _protector = dataProtection.CreateProtector("YouTubeStats.YouTubeOAuth.v1");

    public bool IsConfigured => _opt.IsConfigured;

    public string BuildAuthorizationUrl(string returnPath)
    {
        EnsureConfigured();

        // "state" evita que otra web inicie el flujo en tu nombre (CSRF). Vale 10 minutos.
        var state = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        cache.Set(StateKey(state), returnPath, TimeSpan.FromMinutes(10));

        return QueryHelpers.AddQueryString(AuthorizeEndpoint, new Dictionary<string, string?>
        {
            ["client_id"] = _opt.ClientId,
            ["redirect_uri"] = _opt.RedirectUri,
            ["response_type"] = "code",
            ["scope"] = string.Join(' ', Scopes),
            ["access_type"] = "offline",        // para que Google mande el refresh token
            ["prompt"] = "consent",             // y que lo vuelva a mandar aunque ya hayas autorizado antes
            ["include_granted_scopes"] = "true",
            ["state"] = state
        });
    }

    public async Task<string> HandleCallbackAsync(string code, string state, CancellationToken ct = default)
    {
        EnsureConfigured();

        if (!cache.TryGetValue(StateKey(state), out string? returnPath) || returnPath is null)
            throw new YouTubeAuthRequiredException("La conexión caducó o no se inició desde esta app. Vuelve a pulsar \"Conectar con YouTube\".");
        cache.Remove(StateKey(state));

        var token = await RequestTokenAsync(new Dictionary<string, string>
        {
            ["code"] = code,
            ["client_id"] = _opt.ClientId,
            ["client_secret"] = _opt.ClientSecret,
            ["redirect_uri"] = _opt.RedirectUri,
            ["grant_type"] = "authorization_code"
        }, ct);

        if (string.IsNullOrEmpty(token.RefreshToken))
            throw new YouTubeApiException(
                "Google no devolvió un refresh token. Quita el acceso de la app en https://myaccount.google.com/permissions y vuelve a conectar.");

        // Desde 2024 Google deja desmarcar permisos en la pantalla de consentimiento
        if (token.Scope is not null && !token.Scope.Split(' ').Contains(AnalyticsScope))
            throw new YouTubeApiException("No se concedió el permiso de YouTube Analytics. Vuelve a conectar y deja marcadas todas las casillas.");

        var channel = await GetMyChannelAsync(token.AccessToken, ct);

        // Esta app guarda una sola cuenta: la nueva reemplaza a la anterior
        db.YouTubeAuthTokens.RemoveRange(await db.YouTubeAuthTokens.ToListAsync(ct));
        db.YouTubeAuthTokens.Add(new YouTubeAuthToken
        {
            YouTubeChannelId = channel.Id,
            ChannelTitle = channel.Snippet.Title,
            ProtectedRefreshToken = _protector.Protect(token.RefreshToken),
            ProtectedAccessToken = _protector.Protect(token.AccessToken),
            AccessTokenExpiresAt = DateTime.UtcNow.AddSeconds(token.ExpiresIn),
            Scopes = token.Scope ?? string.Join(' ', Scopes)
        });
        await db.SaveChangesAsync(ct);

        logger.LogInformation("YouTube Analytics conectado para el canal {Title}", channel.Snippet.Title);
        return returnPath;
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken ct = default)
    {
        var row = await db.YouTubeAuthTokens.OrderByDescending(t => t.UpdatedAt).FirstOrDefaultAsync(ct)
                  ?? throw new YouTubeAuthRequiredException("Conecta tu cuenta de YouTube para ver estos datos.");

        try
        {
            if (row.ProtectedAccessToken is not null && row.AccessTokenExpiresAt > DateTime.UtcNow.AddMinutes(2))
                return _protector.Unprotect(row.ProtectedAccessToken);

            EnsureConfigured();
            var token = await RequestTokenAsync(new Dictionary<string, string>
            {
                ["client_id"] = _opt.ClientId,
                ["client_secret"] = _opt.ClientSecret,
                ["refresh_token"] = _protector.Unprotect(row.ProtectedRefreshToken),
                ["grant_type"] = "refresh_token"
            }, ct);

            row.ProtectedAccessToken = _protector.Protect(token.AccessToken);
            row.AccessTokenExpiresAt = DateTime.UtcNow.AddSeconds(token.ExpiresIn);
            row.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            return token.AccessToken;
        }
        catch (Exception ex) when (ex is CryptographicException or GoogleInvalidGrantException)
        {
            // Permiso revocado o caducado (con la app en modo "Prueba", Google lo invalida a los 7 días)
            // o se perdieron las claves de cifrado de Data Protection.
            logger.LogWarning(ex, "El permiso de YouTube Analytics ya no es válido; se borra");
            db.YouTubeAuthTokens.Remove(row);
            await db.SaveChangesAsync(ct);
            throw new YouTubeAuthRequiredException("El permiso de YouTube caducó o fue revocado. Vuelve a conectar tu cuenta.");
        }
    }

    public async Task<YouTubeAuthStatusDto> GetStatusAsync(CancellationToken ct = default)
    {
        var row = await db.YouTubeAuthTokens.AsNoTracking().OrderByDescending(t => t.UpdatedAt).FirstOrDefaultAsync(ct);
        if (row is null) return new YouTubeAuthStatusDto(IsConfigured, false, null, null, null, null, _opt.RedirectUri);

        var localChannelId = await db.Channels.AsNoTracking()
            .Where(c => c.YouTubeChannelId == row.YouTubeChannelId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(ct);

        return new YouTubeAuthStatusDto(
            IsConfigured, true, row.ChannelTitle, row.YouTubeChannelId, localChannelId, row.ConnectedAt, _opt.RedirectUri);
    }

    public async Task DisconnectAsync(CancellationToken ct = default)
    {
        var rows = await db.YouTubeAuthTokens.ToListAsync(ct);
        foreach (var row in rows)
        {
            try
            {
                // Revocar en Google es "de buena fe": si falla, igual se borra aquí
                using var body = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["token"] = _protector.Unprotect(row.ProtectedRefreshToken)
                });
                using var response = await http.PostAsync(RevokeEndpoint, body, ct);
            }
            catch (Exception ex) when (ex is CryptographicException or HttpRequestException)
            {
                logger.LogWarning(ex, "No se pudo revocar el permiso en Google; se borra igualmente");
            }
        }

        db.YouTubeAuthTokens.RemoveRange(rows);
        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<GoogleTokenResponse> RequestTokenAsync(Dictionary<string, string> form, CancellationToken ct)
    {
        using var content = new FormUrlEncodedContent(form);
        using var response = await http.PostAsync(TokenEndpoint, content, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Google OAuth {Status}: {Body}", (int)response.StatusCode, body);
            if (response.StatusCode == HttpStatusCode.BadRequest && body.Contains("invalid_grant"))
                throw new GoogleInvalidGrantException(body);
            if (body.Contains("redirect_uri_mismatch"))
                throw new YouTubeApiException($"La URL de retorno no coincide. En Google Cloud añade exactamente: {_opt.RedirectUri}", body);
            throw new YouTubeApiException($"Google rechazó la petición de token ({(int)response.StatusCode}). Revisa ClientId y ClientSecret.", body);
        }

        return JsonSerializer.Deserialize<GoogleTokenResponse>(body, JsonOpts)
               ?? throw new YouTubeApiException("Respuesta vacía de Google OAuth.", body);
    }

    private async Task<YtChannel> GetMyChannelAsync(string accessToken, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, MyChannelEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
            throw new YouTubeApiException($"No se pudo leer tu canal con el permiso nuevo ({(int)response.StatusCode}).", body);

        var list = JsonSerializer.Deserialize<YtListResponse<YtChannel>>(body, JsonOpts);
        return list?.Items.FirstOrDefault()
               ?? throw new YouTubeApiException("La cuenta de Google con la que entraste no tiene canal de YouTube. Elige la cuenta (o cuenta de marca) del canal.");
    }

    private void EnsureConfigured()
    {
        if (!IsConfigured)
            throw new InvalidOperationException(
                "Falta configurar OAuth. Ejecuta: dotnet user-secrets set \"GoogleOAuth:ClientId\" \"...\" y dotnet user-secrets set \"GoogleOAuth:ClientSecret\" \"...\"");
    }

    private static string StateKey(string state) => $"youtube-oauth-state:{state}";

    private sealed class GoogleTokenResponse
    {
        [JsonPropertyName("access_token")] public string AccessToken { get; set; } = string.Empty;
        [JsonPropertyName("expires_in")] public int ExpiresIn { get; set; }
        [JsonPropertyName("refresh_token")] public string? RefreshToken { get; set; }
        [JsonPropertyName("scope")] public string? Scope { get; set; }
        [JsonPropertyName("token_type")] public string? TokenType { get; set; }
    }

    /// <summary>Google responde "invalid_grant" cuando el code o el refresh token ya no sirven.</summary>
    private sealed class GoogleInvalidGrantException(string body)
        : YouTubeApiException("Google ya no acepta este permiso (invalid_grant).", body);
}