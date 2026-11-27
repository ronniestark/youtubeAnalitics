using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using YouTubeStats.Api.Data;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Models;
using YouTubeStats.Api.Options;
using YouTubeStats.Api.Services.YouTube;

namespace YouTubeStats.Api.Services;

public class ChannelSyncService(
    AppDbContext db,
    IYouTubeApiService youtube,
    IOptions<YouTubeOptions> options,
    ILogger<ChannelSyncService> logger) : IChannelSyncService
{
    private readonly YouTubeOptions _opt = options.Value;

    public async Task<SyncResultDto> SyncChannelAsync(SyncChannelRequest request, CancellationToken ct = default)
    {
        // 1) Canal
        var yt = await youtube.GetChannelAsync(request.IdOrHandle, ct)
                 ?? throw new KeyNotFoundException($"No se encontró el canal '{request.IdOrHandle}' en YouTube.");

        var channel = await db.Channels.FirstOrDefaultAsync(c => c.YouTubeChannelId == yt.Id, ct);
        if (channel is null)
        {
            channel = new Channel { YouTubeChannelId = yt.Id };
            db.Channels.Add(channel);
        }

        channel.Title = yt.Snippet.Title;
        channel.Description = yt.Snippet.Description;
        channel.Handle = yt.Snippet.CustomUrl;
        channel.Country = yt.Snippet.Country;
        channel.PublishedAt = yt.Snippet.PublishedAt.ToUniversalTime();
        channel.ThumbnailUrl = yt.Snippet.Thumbnails?.Best;
        channel.UploadsPlaylistId = yt.ContentDetails.RelatedPlaylists.Uploads;
        channel.SubscriberCount = yt.Statistics.SubscriberCount;
        channel.ViewCount = yt.Statistics.ViewCount;
        channel.VideoCount = yt.Statistics.VideoCount;
        channel.IsOwned = request.IsOwned;
        channel.LastSyncedAt = DateTime.UtcNow;

        channel.Snapshots.Add(new ChannelStatsSnapshot
        {
            SubscriberCount = channel.SubscriberCount,
            ViewCount = channel.ViewCount,
            VideoCount = channel.VideoCount
        });

        // 2) Videos (playlist Uploads → videos.list)
        int created = 0, updated = 0;
        var ytVideos = new List<YtVideo>();

        if (channel.UploadsPlaylistId is not null)
        {
            var max = Math.Clamp(request.MaxVideos ?? _opt.MaxVideosPerSync, 1, 2000);
            var ids = await youtube.GetUploadedVideoIdsAsync(channel.UploadsPlaylistId, max, ct);
            ytVideos = await youtube.GetVideosAsync(ids, ct);

            var existing = await db.Videos
                .Where(v => ids.Contains(v.YouTubeVideoId))
                .ToDictionaryAsync(v => v.YouTubeVideoId, ct);

            foreach (var ytv in ytVideos)
            {
                if (!existing.TryGetValue(ytv.Id, out var video))
                {
                    video = new Video();
                    db.Videos.Add(video);
                    created++;
                }
                else updated++;

                VideoMapper.Apply(video, ytv, _opt.ShortMaxDurationSeconds);
                video.Channel = channel;
                video.Source = VideoSource.Channel;
                video.Snapshots.Add(new VideoStatsSnapshot
                {
                    ViewCount = video.ViewCount,
                    LikeCount = video.LikeCount,
                    CommentCount = video.CommentCount
                });
            }
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Canal {Title} sincronizado: {Created} nuevos, {Updated} actualizados",
            channel.Title, created, updated);

        return new SyncResultDto(ChannelDto.From(channel), ytVideos.Count, created, updated);
    }
}