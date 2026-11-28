using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using YouTubeStats.Api.Data;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Models;
using YouTubeStats.Api.Options;
using YouTubeStats.Api.Services.YouTube;

namespace YouTubeStats.Api.Services;

public class ViralShortsService(
    AppDbContext db,
    IYouTubeApiService youtube,
    IOptions<YouTubeOptions> options) : IViralShortsService
{
    private readonly YouTubeOptions _opt = options.Value;

    public async Task<List<VideoDto>> SyncViralShortsAsync(SyncViralShortsRequest request, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow.AddDays(-request.DaysBack);

        // search.list (100 unidades por página de 50) → videos.list (1 unidad por 50)
        var ids = await youtube.SearchPopularShortVideoIdsAsync(
            request.Query, request.RegionCode, since, request.MaxResults, ct);
        var ytVideos = await youtube.GetVideosAsync(ids, ct);

        var existing = await db.Videos
            .Where(v => ids.Contains(v.YouTubeVideoId))
            .ToDictionaryAsync(v => v.YouTubeVideoId, ct);

        var result = new List<Video>();
        foreach (var ytv in ytVideos)
        {
            if (!existing.TryGetValue(ytv.Id, out var video))
            {
                video = new Video { Source = VideoSource.ViralSearch };
                db.Videos.Add(video);
            }

            VideoMapper.Apply(video, ytv, _opt.ShortMaxDurationSeconds);
            video.Snapshots.Add(new VideoStatsSnapshot
            {
                ViewCount = video.ViewCount,
                LikeCount = video.LikeCount,
                CommentCount = video.CommentCount
            });

            // "videoDuration=short" de YouTube es < 4 min; nos quedamos solo con los Shorts reales.
            if (video.IsShort) result.Add(video);
             VideoMapper.Apply(video, ytv, _opt.ShortMaxDurationSeconds);
            if (video.Source == VideoSource.ViralSearch)
            {
                // Guardamos qué búsqueda lo encontró para filtrar las tendencias por tema y país
                video.DiscoveryQuery = string.IsNullOrWhiteSpace(request.Query) ? null : request.Query.Trim();
                video.DiscoveryRegion = string.IsNullOrWhiteSpace(request.RegionCode) ? null : request.RegionCode.Trim().ToUpperInvariant();
            }
        }

        await db.SaveChangesAsync(ct);
        return result.OrderByDescending(v => v.ViewCount).Select(VideoDto.From).ToList();
    }

    public async Task<List<VideoDto>> GetViralShortsAsync(int daysBack, int take, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow.AddDays(-daysBack);
        var videos = await db.Videos.AsNoTracking()
            .Where(v => v.Source == VideoSource.ViralSearch && v.IsShort && v.PublishedAt >= since)
            .OrderByDescending(v => v.ViewCount)
            .Take(take)
            .ToListAsync(ct);
        return videos.Select(VideoDto.From).ToList();
    }
}