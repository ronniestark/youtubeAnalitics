using System.Xml;
using YouTubeStats.Api.Models;
using YouTubeStats.Api.Services.YouTube;

namespace YouTubeStats.Api.Services;

/// <summary>Copia los datos de la respuesta de YouTube a nuestra entidad Video.</summary>
public static class VideoMapper
{
    public static void Apply(Video target, YtVideo src, int shortMaxSeconds)
    {
        target.YouTubeVideoId = src.Id;
        target.YouTubeChannelId = src.Snippet.ChannelId;
        target.ChannelTitle = Truncate(src.Snippet.ChannelTitle, 200);
        target.Title = Truncate(src.Snippet.Title, 200);
        target.Description = src.Snippet.Description;
        target.PublishedAt = src.Snippet.PublishedAt.ToUniversalTime();
        target.Tags = src.Snippet.Tags ?? new List<string>();
        target.CategoryId = src.Snippet.CategoryId;
        target.DefaultLanguage = src.Snippet.DefaultLanguage ?? src.Snippet.DefaultAudioLanguage;
        target.ThumbnailUrl = src.Snippet.Thumbnails?.Best;

        target.DurationSeconds = ParseDurationSeconds(src.ContentDetails.Duration);
        target.IsShort = IsShort(target, shortMaxSeconds);

        target.ViewCount = src.Statistics.ViewCount;
        target.LikeCount = src.Statistics.LikeCount;
        target.CommentCount = src.Statistics.CommentCount;
        target.LastSyncedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Heurística: YouTube Data API no expone "es Short". Consideramos Short todo video
    /// de hasta ShortMaxDurationSeconds (180 s por defecto). Puede haber falsos positivos
    /// (un video horizontal de 2 min), es la limitación conocida de la API pública.
    /// </summary>
    private static bool IsShort(Video v, int shortMaxSeconds) =>
        v.DurationSeconds > 0 && v.DurationSeconds <= shortMaxSeconds; // 0 = directo/estreno

    /// <summary>"PT1M5S" → 65. XmlConvert entiende el formato ISO 8601.</summary>
    public static int ParseDurationSeconds(string isoDuration)
    {
        try { return (int)XmlConvert.ToTimeSpan(isoDuration).TotalSeconds; }
        catch (FormatException) { return 0; }
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];
}