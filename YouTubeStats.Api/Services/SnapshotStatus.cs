using YouTubeStats.Api.Dtos;

namespace YouTubeStats.Api.Services;

/// <summary>
/// Estado de la sincronización automática. Es un singleton: el SnapshotWorker lo actualiza
/// y GET /api/system/status lo lee para mostrarlo en el front.
/// </summary>
public class SnapshotStatus
{
    private readonly Lock _gate = new();
    private SnapshotWorkerStatusDto _current = new(false, 0, null, null, null, 0, null, null);

    public SnapshotWorkerStatusDto Current
    {
        get { lock (_gate) return _current; }
    }

    public void Update(Func<SnapshotWorkerStatusDto, SnapshotWorkerStatusDto> change)
    {
        lock (_gate) _current = change(_current);
    }
}