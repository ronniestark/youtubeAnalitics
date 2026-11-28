namespace YouTubeStats.Api.Dtos;

public record SnapshotWorkerStatusDto(
    bool Enabled,
    double IntervalHours,
    DateTime? LastCheckAt,
    DateTime? LastSyncAt,
    DateTime? NextCheckAt,
    int ChannelsSyncedLastRun,
    string? LastError,
    DateTime? LastErrorAt);

public record SystemStatusDto(
    DateTime ServerTimeUtc,
    SnapshotWorkerStatusDto Snapshots,
    bool YouTubeOAuthConfigured,
    bool YouTubeAnalyticsConnected);