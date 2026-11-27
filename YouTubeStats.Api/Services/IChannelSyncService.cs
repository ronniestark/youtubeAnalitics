using YouTubeStats.Api.Dtos;

namespace YouTubeStats.Api.Services;

public interface IChannelSyncService
{
    /// <summary>Trae el canal y sus videos desde YouTube y los guarda/actualiza en la BD.</summary>
    Task<SyncResultDto> SyncChannelAsync(SyncChannelRequest request, CancellationToken ct = default);
}