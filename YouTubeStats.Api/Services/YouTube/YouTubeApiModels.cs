using System.Text.Json.Serialization;

namespace YouTubeStats.Api.Services.YouTube;

// Clases que reflejan el JSON que devuelve YouTube Data API v3.
// Solo incluimos los campos que usamos. Ojo: YouTube manda los contadores
// como texto ("12345"), por eso el JsonSerializer se configura con
// NumberHandling = AllowReadingFromString en YouTubeApiService.

public class YtListResponse<T>
{
    public string? NextPageToken { get; set; }
    public List<T> Items { get; set; } = new();
}

public class YtThumbnail { public string? Url { get; set; } }

public class YtThumbnails
{
    public YtThumbnail? Default { get; set; }
    public YtThumbnail? Medium { get; set; }
    public YtThumbnail? High { get; set; }

    public string? Best => High?.Url ?? Medium?.Url ?? Default?.Url;
}

// ---------- channels.list ----------
public class YtChannel
{
    public string Id { get; set; } = string.Empty;
    public YtChannelSnippet Snippet { get; set; } = new();
    public YtChannelStatistics Statistics { get; set; } = new();
    public YtChannelContentDetails ContentDetails { get; set; } = new();
}

public class YtChannelSnippet
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? CustomUrl { get; set; }
    public DateTime PublishedAt { get; set; }
    public string? Country { get; set; }
    public YtThumbnails? Thumbnails { get; set; }
}

public class YtChannelStatistics
{
    public long ViewCount { get; set; }
    public long SubscriberCount { get; set; }
    public long VideoCount { get; set; }
    public bool HiddenSubscriberCount { get; set; }
}

public class YtChannelContentDetails
{
    public YtRelatedPlaylists RelatedPlaylists { get; set; } = new();
}

public class YtRelatedPlaylists
{
    public string? Uploads { get; set; }
}

// ---------- playlistItems.list ----------
public class YtPlaylistItem
{
    public YtPlaylistItemContentDetails ContentDetails { get; set; } = new();
}

public class YtPlaylistItemContentDetails
{
    public string VideoId { get; set; } = string.Empty;
}

// ---------- videos.list ----------
public class YtVideo
{
    public string Id { get; set; } = string.Empty;
    public YtVideoSnippet Snippet { get; set; } = new();
    public YtVideoStatistics Statistics { get; set; } = new();
    public YtVideoContentDetails ContentDetails { get; set; } = new();
}

public class YtVideoSnippet
{
    public string ChannelId { get; set; } = string.Empty;
    public string ChannelTitle { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime PublishedAt { get; set; }
    public List<string>? Tags { get; set; }
    public string? CategoryId { get; set; }
    public string? DefaultLanguage { get; set; }
    public string? DefaultAudioLanguage { get; set; }
    public YtThumbnails? Thumbnails { get; set; }
}

public class YtVideoStatistics
{
    public long ViewCount { get; set; }
    public long LikeCount { get; set; }
    public long CommentCount { get; set; }
}

public class YtVideoContentDetails
{
    /// <summary>Duración ISO 8601, ej. "PT1M5S".</summary>
    public string Duration { get; set; } = "PT0S";
}

// ---------- search.list ----------
public class YtSearchResult
{
    public YtSearchId Id { get; set; } = new();
}

public class YtSearchId
{
    [JsonPropertyName("videoId")]
    public string? VideoId { get; set; }
}