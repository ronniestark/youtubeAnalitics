using System.Globalization;
using Microsoft.EntityFrameworkCore;
using YouTubeStats.Api.Data;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Services.YouTube;

namespace YouTubeStats.Api.Services;

/// <summary>
/// "¿Cuántos suscriptores gané con cada video?" Este dato es privado: solo lo da
/// YouTube Analytics API con OAuth. YouTube atribuye cada suscripción al video en
/// cuya página (o en el feed de Shorts) se hizo; las que llegan desde tu página de
/// canal, la búsqueda u otras pantallas no cuentan para ningún video, por eso la suma
/// por video siempre es menor que el total del canal.
/// </summary>
public class AudienceService(
    AppDbContext db,
    IYouTubeAnalyticsClient analytics,
    IYouTubeOAuthService oauth) : IAudienceService
{
    public async Task<SubscribersReportDto> GetSubscribersByVideoAsync(
        int channelId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var channel = await db.Channels.AsNoTracking().FirstOrDefaultAsync(c => c.Id == channelId, ct)
                      ?? throw new KeyNotFoundException($"Canal {channelId} no existe. Sincronízalo primero.");

        var auth = await oauth.GetStatusAsync(ct);
        if (!auth.Connected)
            throw new YouTubeAuthRequiredException("Conecta tu cuenta de YouTube para ver los suscriptores que ganó cada video.");

        // 1) Por video ("Top videos": máximo 200 filas, ordenadas por vistas)
        var perVideo = await analytics.QueryAsync(new AnalyticsQuery(from, to,
            Metrics: "views,estimatedMinutesWatched,averageViewDuration,averageViewPercentage,subscribersGained,subscribersLost",
            Dimensions: "video", Sort: "-views", MaxResults: 200), ct);

        // 2) Totales del canal en el mismo periodo
        var totals = await analytics.QueryAsync(new AnalyticsQuery(from, to,
            Metrics: "views,estimatedMinutesWatched,subscribersGained,subscribersLost"), ct);

        // 3) Día por día (para la gráfica de ganados y perdidos)
        var daily = await analytics.QueryAsync(new AnalyticsQuery(from, to,
            Metrics: "views,subscribersGained,subscribersLost", Dimensions: "day", Sort: "day"), ct);

        var rows = perVideo.Read().ToList();
        var ids = rows.Select(r => r.GetString("video")).ToList();
        var videos = await db.Videos.AsNoTracking()
            .Where(v => ids.Contains(v.YouTubeVideoId))
            .ToDictionaryAsync(v => v.YouTubeVideoId, ct);

        var items = rows
            .Select(r =>
            {
                var id = r.GetString("video");
                var video = videos.GetValueOrDefault(id);
                var dto = video is null ? null : VideoDto.From(video);
                var views = r.GetLong("views");
                var gained = r.GetLong("subscribersGained");
                var lost = r.GetLong("subscribersLost");

                return new VideoSubscribersDto(
                    id, video?.Id, video?.Title ?? id, video?.ThumbnailUrl, video?.IsShort ?? false, video?.PublishedAt,
                    dto?.Url ?? $"https://www.youtube.com/watch?v={id}",
                    views,
                    Math.Round(r.GetDouble("estimatedMinutesWatched"), 1),
                    Math.Round(r.GetDouble("averageViewDuration"), 1),
                    Math.Round(r.GetDouble("averageViewPercentage"), 1),
                    gained, lost, gained - lost,
                    views > 0 ? Math.Round(gained * 1000.0 / views, 2) : 0);
            })
            .OrderByDescending(x => x.NetSubscribers)
            .ThenByDescending(x => x.SubscribersGained)
            .ToList();

        var total = totals.Read().FirstOrDefault();
        var days = daily.Read()
            .Select(r => new DailySubscribersDto(
                DateOnly.ParseExact(r.GetString("day"), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                r.GetLong("views"), r.GetLong("subscribersGained"), r.GetLong("subscribersLost")))
            .ToList();

        return new SubscribersReportDto(
            channelId, from, to,
            auth.ChannelTitle ?? "",
            string.Equals(auth.YouTubeChannelId, channel.YouTubeChannelId, StringComparison.Ordinal),
            total?.GetLong("subscribersGained") ?? 0,
            total?.GetLong("subscribersLost") ?? 0,
            total?.GetLong("views") ?? 0,
            Math.Round(total?.GetDouble("estimatedMinutesWatched") ?? 0, 1),
            items.Sum(i => i.SubscribersGained),
            items,
            days);
    }
}