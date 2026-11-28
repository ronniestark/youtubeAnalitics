using Microsoft.EntityFrameworkCore;
using YouTubeStats.Api.Data;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Models;

namespace YouTubeStats.Api.Services;

/// <summary>
/// Crecimiento a partir de las fotos (snapshots) que se guardan en cada sincronización.
/// YouTube Data API solo dice cuántas vistas tiene un video HOY; comparando fotos de
/// distintos momentos sabemos cuántas ganó en los últimos días y a qué ritmo.
/// </summary>
public class GrowthService(AppDbContext db) : IGrowthService
{
    /// <summary>Con menos de 12 h entre la primera y la última foto no se puede medir un ritmo fiable.</summary>
    private const double MinHistoryHours = 12;

    /// <summary>Un video con menos de 7 días es "Nuevo": aún es pronto para juzgarlo.</summary>
    private const int NewVideoDays = 7;

    private record SnapshotPoint(int VideoId, DateTime CapturedAt, long ViewCount);

    // ------------------------------------------------------------------ historial del canal

    public async Task<ChannelHistoryDto?> GetChannelHistoryAsync(int channelId, int days, CancellationToken ct = default)
    {
        if (!await db.Channels.AnyAsync(c => c.Id == channelId, ct)) return null;

        var since = DateTime.UtcNow.AddDays(-days);
        var snaps = await db.ChannelStatsSnapshots.AsNoTracking()
            .Where(s => s.ChannelId == channelId && s.CapturedAt >= since)
            .OrderBy(s => s.CapturedAt)
            .ToListAsync(ct);

        var points = new List<ChannelHistoryPointDto>(snaps.Count);
        for (var i = 0; i < snaps.Count; i++)
        {
            var s = snaps[i];
            var prev = i > 0 ? snaps[i - 1] : null;
            points.Add(new ChannelHistoryPointDto(
                s.CapturedAt, s.SubscriberCount, s.ViewCount, s.VideoCount,
                prev is null ? 0 : s.SubscriberCount - prev.SubscriberCount,
                prev is null ? 0 : s.ViewCount - prev.ViewCount));
        }

        return new ChannelHistoryDto(
            channelId, days, snaps.Count,
            snaps.FirstOrDefault()?.CapturedAt, snaps.LastOrDefault()?.CapturedAt,
            snaps.Count >= 2 ? snaps[^1].SubscriberCount - snaps[0].SubscriberCount : 0,
            snaps.Count >= 2 ? snaps[^1].ViewCount - snaps[0].ViewCount : 0,
            points);
    }

    // ------------------------------------------------------------------ en crecimiento / muertos

    public async Task<MomentumReportDto?> GetGrowingAsync(int channelId, int windowDays, int take, CancellationToken ct = default)
    {
        var report = await BuildMomentumAsync(channelId, windowDays, minAgeDays: 30, maxViewsPerDay: 1, ct);
        if (report is null) return null;

        var items = report.HasEnoughHistory
            ? report.Items
                .Where(i => i.ViewsGained > 0)
                .OrderByDescending(i => i.ViewsGained)
            // Sin historial todavía: estimación con el ritmo promedio de los videos de los últimos 60 días
            : report.Items
                .Where(i => i.Video.PublishedAt >= DateTime.UtcNow.AddDays(-60))
                .OrderByDescending(i => i.LifetimeViewsPerDay);

        return report with { Items = items.Take(take).ToList() };
    }

    public async Task<MomentumReportDto?> GetDeadAsync(
        int channelId, int windowDays, int minAgeDays, double maxViewsPerDay, int take, CancellationToken ct = default)
    {
        var report = await BuildMomentumAsync(channelId, windowDays, minAgeDays, maxViewsPerDay, ct);
        if (report is null) return null;

        var items = report.Items
            .Where(i => i.Status == MomentumStatus.Muerto)
            .OrderBy(i => i.RecentViewsPerDay ?? i.LifetimeViewsPerDay)   // los más quietos primero
            .ThenBy(i => i.Video.PublishedAt);                            // y, a igualdad, los más viejos

        return report with { Items = items.Take(take).ToList() };
    }

    private async Task<MomentumReportDto?> BuildMomentumAsync(
        int channelId, int windowDays, int minAgeDays, double maxViewsPerDay, CancellationToken ct)
    {
        if (!await db.Channels.AnyAsync(c => c.Id == channelId, ct)) return null;

        var now = DateTime.UtcNow;
        var windowStart = now.AddDays(-windowDays);
        // También cargamos fotos anteriores a la ventana para tener un punto de partida
        var loadFrom = windowStart.AddDays(-Math.Max(windowDays, 3));

        var videos = await db.Videos.AsNoTracking()
            .Where(v => v.ChannelId == channelId)
            .ToListAsync(ct);

        var snapshots = await db.VideoStatsSnapshots.AsNoTracking()
            .Where(s => s.Video.ChannelId == channelId && s.CapturedAt >= loadFrom)
            .OrderBy(s => s.CapturedAt)
            .Select(s => new SnapshotPoint(s.VideoId, s.CapturedAt, s.ViewCount))
            .ToListAsync(ct);
        var byVideo = snapshots.GroupBy(s => s.VideoId).ToDictionary(g => g.Key, g => g.ToList());

        var syncTimes = await db.ChannelStatsSnapshots.AsNoTracking()
            .Where(s => s.ChannelId == channelId && s.CapturedAt >= loadFrom)
            .OrderBy(s => s.CapturedAt)
            .Select(s => s.CapturedAt)
            .ToListAsync(ct);

        DateTime? historyFrom = syncTimes.Count > 0 ? syncTimes[0] : null;
        DateTime? historyTo = syncTimes.Count > 0 ? syncTimes[^1] : null;
        var historyHours = historyFrom is null ? 0 : Math.Round((historyTo!.Value - historyFrom.Value).TotalHours, 1);

        var items = videos
            .Select(v => Measure(v, byVideo.GetValueOrDefault(v.Id) ?? [], now, windowStart, minAgeDays, maxViewsPerDay))
            .ToList();

        var counts = items.GroupBy(i => i.Status.ToString()).ToDictionary(g => g.Key, g => g.Count());

        return new MomentumReportDto(
            channelId, windowDays, historyHours >= MinHistoryHours,
            historyFrom, historyTo, historyHours, syncTimes.Count, counts, items);
    }

    private static VideoMomentumDto Measure(
        Video v, List<SnapshotPoint> snaps, DateTime now, DateTime windowStart, int minAgeDays, double maxViewsPerDay)
    {
        var ageDays = (now - v.PublishedAt).TotalDays;
        var lifetime = v.ViewsPerDay;

        // Punto de partida: la última foto antes de que empiece la ventana; si no hay, la primera que exista
        var baseline = snaps.LastOrDefault(s => s.CapturedAt <= windowStart) ?? snaps.FirstOrDefault();
        var latest = snaps.LastOrDefault();
        var spanDays = baseline is null || latest is null ? 0 : (latest.CapturedAt - baseline.CapturedAt).TotalDays;
        var hasData = spanDays * 24 >= MinHistoryHours;

        long? gained = null;
        double? rate = null, growthPct = null, acceleration = null;
        if (hasData)
        {
            // Max(0, ...) porque YouTube a veces descuenta vistas falsas y el total baja
            gained = Math.Max(0, latest!.ViewCount - baseline!.ViewCount);
            rate = Math.Round(gained.Value / spanDays, 1);
            growthPct = baseline.ViewCount > 0 ? Math.Round(gained.Value * 100.0 / baseline.ViewCount, 2) : null;
            acceleration = lifetime > 0 ? Math.Round(rate.Value / lifetime, 2) : null;
        }

        // Última vez que subieron las vistas entre dos fotos seguidas
        DateTime? lastGrowth = null;
        for (var i = snaps.Count - 1; i > 0; i--)
        {
            if (snaps[i].ViewCount > snaps[i - 1].ViewCount) { lastGrowth = snaps[i].CapturedAt; break; }
        }
        double? daysWithoutGrowth = snaps.Count >= 2
            ? Math.Round((now - (lastGrowth ?? snaps[0].CapturedAt)).TotalDays, 1)
            : null;

        var sparkFrom = baseline?.CapturedAt ?? windowStart;
        var spark = Stats.Downsample(snaps.Where(s => s.CapturedAt >= sparkFrom).Select(s => s.ViewCount).ToList(), 24);

        return new VideoMomentumDto(
            VideoDto.From(v),
            Classify(ageDays, hasData, rate, lifetime, minAgeDays, maxViewsPerDay),
            gained, growthPct, rate, lifetime, acceleration, lastGrowth, daysWithoutGrowth, spark);
    }

    private static MomentumStatus Classify(
        double ageDays, bool hasData, double? rate, double lifetime, int minAgeDays, double maxViewsPerDay)
    {
        if (ageDays < NewVideoDays) return MomentumStatus.Nuevo;

        if (!hasData || rate is null)
            // Sin fotos suficientes solo podemos estimar con el promedio de toda su vida
            return ageDays >= minAgeDays && lifetime < maxViewsPerDay ? MomentumStatus.Muerto : MomentumStatus.SinDatos;

        if (ageDays >= minAgeDays && rate.Value < maxViewsPerDay) return MomentumStatus.Muerto;
        if (rate.Value >= Math.Max(lifetime * 1.25, 2)) return MomentumStatus.Creciendo;  // 25 % por encima de su promedio
        if (rate.Value < lifetime * 0.5) return MomentumStatus.Enfriandose;
        return MomentumStatus.Estable;
    }

    // ------------------------------------------------------------------ detalle de un video

    public async Task<VideoDetailDto?> GetVideoDetailAsync(int videoId, CancellationToken ct = default)
    {
        var video = await db.Videos.AsNoTracking().FirstOrDefaultAsync(v => v.Id == videoId, ct);
        if (video is null) return null;

        var since = DateTime.UtcNow.AddDays(-365);
        var history = await db.VideoStatsSnapshots.AsNoTracking()
            .Where(s => s.VideoId == videoId && s.CapturedAt >= since)
            .OrderBy(s => s.CapturedAt)
            .Select(s => new VideoHistoryPointDto(s.CapturedAt, s.ViewCount, s.LikeCount, s.CommentCount))
            .ToListAsync(ct);

        int? rank = null;
        var peerCount = 0;
        double median = 0;
        double? vsMedian = null;

        if (video.ChannelId is int channelId)
        {
            // Se compara con los videos del mismo formato: un Short contra Shorts, un largo contra largos
            var peerViews = await db.Videos.AsNoTracking()
                .Where(v => v.ChannelId == channelId && v.IsShort == video.IsShort)
                .Select(v => v.ViewCount)
                .ToListAsync(ct);

            peerCount = peerViews.Count;
            rank = peerViews.Count(x => x > video.ViewCount) + 1;
            median = Stats.Median(peerViews.Select(x => (double)x));
            vsMedian = median > 0 ? Math.Round(video.ViewCount / median, 2) : null;
        }

        return new VideoDetailDto(
            VideoDto.From(video), video.Description, video.ChannelId,
            rank, peerCount, median, vsMedian, history);
    }
}