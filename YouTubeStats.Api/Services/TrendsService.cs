using Microsoft.EntityFrameworkCore;
using YouTubeStats.Api.Data;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Models;

namespace YouTubeStats.Api.Services;

/// <summary>
/// Tendencias de Shorts a partir de lo que trajo POST /api/shorts/viral/sync.
/// Aquí no se llama a YouTube: solo se analizan los Shorts que ya están en la base de datos.
/// </summary>
public class TrendsService(AppDbContext db) : ITrendsService
{
    private static readonly (int Min, int Max, string Label)[] DurationBuckets =
    [
        (1, 15, "1–15 s"), (16, 30, "16–30 s"), (31, 60, "31–60 s"), (61, 90, "61–90 s"), (91, 180, "91–180 s")
    ];

    /// <summary>Hashtags que casi todos usan y que no dicen nada del tema.</summary>
    private static readonly HashSet<string> GenericHashtags = ["#shorts", "#short", "#viral", "#fyp", "#parati", "#foryou", "#youtubeshorts"];

    public async Task<ShortsTrendsDto> GetShortsTrendsAsync(
        string? query, string? regionCode, int daysBack, int take, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow.AddDays(-daysBack);
        var q = db.Videos.AsNoTracking()
            .Where(v => v.Source == VideoSource.ViralSearch && v.IsShort && v.PublishedAt >= since);

        var topic = string.IsNullOrWhiteSpace(query) ? null : query.Trim();
        var region = string.IsNullOrWhiteSpace(regionCode) ? null : regionCode.Trim().ToUpperInvariant();
        if (topic is not null) q = q.Where(v => v.DiscoveryQuery == topic);
        if (region is not null) q = q.Where(v => v.DiscoveryRegion == region);

        var shorts = await q.OrderByDescending(v => v.ViewCount).Take(500).ToListAsync(ct);

        // Velocidad = vistas por hora desde que se publicó (medidas en la última sincronización)
        var trending = shorts
            .Select(v =>
            {
                var hours = Math.Max((v.LastSyncedAt - v.PublishedAt).TotalHours, 1);
                return new TrendingShortDto(VideoDto.From(v), Math.Round(v.ViewCount / hours, 0), Math.Round(hours, 1), v.DiscoveryQuery);
            })
            .OrderByDescending(t => t.ViewsPerHour)
            .Take(take)
            .ToList();

        var hashtags = shorts
            .SelectMany(v => TextAnalysis.ExtractHashtags(v.Title + " " + v.Description).Select(h => (Tag: h, v.ViewCount)))
            .Where(x => !GenericHashtags.Contains(x.Tag))
            .GroupBy(x => x.Tag)
            .Where(g => g.Count() >= 2)
            .Select(g => new HashtagStatDto(g.Key, g.Count(), Math.Round(g.Average(x => x.ViewCount), 0)))
            .OrderByDescending(h => h.Shorts).ThenByDescending(h => h.AvgViews)
            .Take(15)
            .ToList();

        var durations = DurationBuckets
            .Select(b =>
            {
                var items = shorts.Where(v => v.DurationSeconds >= b.Min && v.DurationSeconds <= b.Max).ToList();
                return new DurationBucketDto(
                    b.Label, b.Min, b.Max, items.Count,
                    items.Count == 0 ? 0 : Math.Round(items.Average(v => v.ViewCount), 0),
                    Stats.Median(items.Select(v => (double)v.ViewCount)));
            })
            .ToList();

        var hours = shorts
            .GroupBy(v => v.PublishedAt.Hour)
            .Select(g => new HourStatDto(g.Key, g.Count(), Math.Round(g.Average(v => v.ViewCount), 0)))
            .OrderBy(h => h.HourUtc)
            .ToList();

        var channels = shorts
            .GroupBy(v => new { v.YouTubeChannelId, v.ChannelTitle })
            .Select(g => new TrendChannelDto(g.Key.ChannelTitle, g.Key.YouTubeChannelId, g.Count(), g.Sum(v => v.ViewCount)))
            .OrderByDescending(c => c.TotalViews)
            .Take(8)
            .ToList();

        return new ShortsTrendsDto(
            topic, region, daysBack, shorts.Count,
            Stats.Median(shorts.Select(v => (double)v.ViewCount)),
            shorts.Count == 0 ? 0 : Math.Round(shorts.Average(v => v.EngagementRate), 2),
            shorts.Count == 0 ? null : shorts.Max(v => v.LastSyncedAt),
            trending,
            hashtags,
            AnalyticsService.TopKeywords(shorts, minVideos: 3, take: 15),
            durations,
            hours,
            channels);
    }

    public async Task<List<ViralSearchDto>> GetRecentSearchesAsync(int take, CancellationToken ct = default)
    {
        var rows = await db.Videos.AsNoTracking()
            .Where(v => v.Source == VideoSource.ViralSearch)
            .GroupBy(v => new { v.DiscoveryQuery, v.DiscoveryRegion })
            .Select(g => new { g.Key.DiscoveryQuery, g.Key.DiscoveryRegion, Count = g.Count(), Last = g.Max(v => v.LastSyncedAt) })
            .OrderByDescending(x => x.Last)
            .Take(take)
            .ToListAsync(ct);

        // SpecifyKind: el resultado de un MAX() no siempre pasa por el conversor de fechas UTC
        return rows
            .Select(r => new ViralSearchDto(r.DiscoveryQuery, r.DiscoveryRegion, r.Count, DateTime.SpecifyKind(r.Last, DateTimeKind.Utc)))
            .ToList();
    }
}