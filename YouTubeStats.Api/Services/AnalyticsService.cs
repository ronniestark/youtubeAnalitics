using Microsoft.EntityFrameworkCore;
using YouTubeStats.Api.Data;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Models;

namespace YouTubeStats.Api.Services;

public class AnalyticsService(AppDbContext db) : IAnalyticsService
{
    public async Task<ChannelSummaryDto?> GetChannelSummaryAsync(int channelId, int daysBack, CancellationToken ct = default)
    {
        var channel = await db.Channels.AsNoTracking().FirstOrDefaultAsync(c => c.Id == channelId, ct);
        if (channel is null) return null;

        var since = DateTime.UtcNow.AddDays(-daysBack);
        var videos = await db.Videos.AsNoTracking()
            .Where(v => v.ChannelId == channelId && v.PublishedAt >= since)
            .ToListAsync(ct);

        var shorts = videos.Where(v => v.IsShort).ToList();
        var longs = videos.Where(v => !v.IsShort).ToList();

        // Crecimiento de suscriptores entre la primera y la última foto guardada
        var snapshots = await db.ChannelStatsSnapshots.AsNoTracking()
            .Where(s => s.ChannelId == channelId)
            .OrderBy(s => s.CapturedAt)
            .Select(s => s.SubscriberCount)
            .ToListAsync(ct);
        long? gained = snapshots.Count >= 2 ? snapshots[^1] - snapshots[0] : null;

        return new ChannelSummaryDto(
            ChannelDto.From(channel),
            Stats(shorts),
            Stats(longs),
            shorts.OrderByDescending(v => v.ViewCount).Take(10).Select(VideoDto.From).ToList(),
            longs.OrderByDescending(v => v.ViewCount).Take(10).Select(VideoDto.From).ToList(),
            BestPublishSlots(videos),
            TopKeywords(videos),
            gained);
    }

    public async Task<List<VideoDto>> GetVideosAsync(
        int channelId, bool? onlyShorts, string orderBy, string direction, int minAgeDays, int take, CancellationToken ct = default)
    {
        var q = db.Videos.AsNoTracking().Where(v => v.ChannelId == channelId);
        if (onlyShorts is not null) q = q.Where(v => v.IsShort == onlyShorts);

        // Deja fuera los videos demasiado nuevos (todavía no tuvieron tiempo de acumular vistas).
        if (minAgeDays > 0)
        {
            var cutoff = DateTime.UtcNow.AddDays(-minAgeDays);
            q = q.Where(v => v.PublishedAt <= cutoff);
        }

        var asc = string.Equals(direction, "asc", StringComparison.OrdinalIgnoreCase);
        var key = orderBy.ToLowerInvariant();

        // engagement y viewsPerDay son propiedades calculadas (no son columnas): se ordenan en memoria.
        if (key is "engagement" or "viewsperday")
        {
            var all = await q.ToListAsync(ct);
            Func<Video, double> sel = key == "engagement" ? v => v.EngagementRate : v => v.ViewsPerDay;
            var sorted = asc ? all.OrderBy(sel) : all.OrderByDescending(sel);
            return sorted.Take(take).Select(VideoDto.From).ToList();
        }

        q = key switch
        {
            "likes" => asc ? q.OrderBy(v => v.LikeCount) : q.OrderByDescending(v => v.LikeCount),
            "comments" => asc ? q.OrderBy(v => v.CommentCount) : q.OrderByDescending(v => v.CommentCount),
            "recent" => asc ? q.OrderBy(v => v.PublishedAt) : q.OrderByDescending(v => v.PublishedAt),
            _ => asc ? q.OrderBy(v => v.ViewCount) : q.OrderByDescending(v => v.ViewCount)
        };

        var list = await q.Take(take).ToListAsync(ct);
        return list.Select(VideoDto.From).ToList();
    }

    public async Task<List<VideoDto>> GetTopShortsAsync(int channelId, int daysBack, int take, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow.AddDays(-daysBack);
        var list = await db.Videos.AsNoTracking()
            .Where(v => v.ChannelId == channelId && v.IsShort && v.PublishedAt >= since)
            .OrderByDescending(v => v.ViewCount)
            .Take(take)
            .ToListAsync(ct);
        return list.Select(VideoDto.From).ToList();
    }

    // ---------- cálculos en memoria ----------

    internal static FormatStatsDto Stats(List<Video> v) => v.Count == 0
        ? new FormatStatsDto(0, 0, 0, 0, 0)
        : new FormatStatsDto(
            v.Count,
            v.Sum(x => x.ViewCount),
            Math.Round(v.Average(x => x.ViewCount), 0),
            Math.Round(v.Average(x => x.EngagementRate), 2),
            Math.Round(v.Average(x => x.DurationSeconds), 0));

    /// <summary>Día + hora (UTC) en que se publicaron los videos con más vistas promedio.</summary>
    internal static List<PublishSlotDto> BestPublishSlots(List<Video> videos) => videos
        .GroupBy(v => new { v.PublishedAt.DayOfWeek, v.PublishedAt.Hour })
        .Where(g => g.Count() >= 2)                 // evita conclusiones con un solo video
        .Select(g => new PublishSlotDto(
            g.Key.DayOfWeek.ToString(), g.Key.Hour, g.Count(), Math.Round(g.Average(v => v.ViewCount), 0)))
        .OrderByDescending(s => s.AvgViews)
        .Take(5)
        .ToList();

    /// <summary>Palabras de títulos/tags que aparecen en los videos con más vistas promedio.</summary>
    internal static List<KeywordStatDto> TopKeywords(List<Video> videos, int minVideos = 2, int take = 15) => videos
        .SelectMany(v => TextAnalysis.ExtractKeywords(v.Title, v.Tags).Select(k => (k, v.ViewCount)))
        .GroupBy(x => x.k)
        .Where(g => g.Count() >= minVideos)
        .Select(g => new KeywordStatDto(g.Key, g.Count(), Math.Round(g.Average(x => x.ViewCount), 0)))
        .OrderByDescending(k => k.AvgViews)
        .Take(take)
        .ToList();
}