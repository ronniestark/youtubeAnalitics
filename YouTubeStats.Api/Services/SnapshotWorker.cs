using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using YouTubeStats.Api.Data;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Options;

namespace YouTubeStats.Api.Services;

/// <summary>
/// Tarea en segundo plano que vive mientras la API está encendida.
/// Cada <see cref="SnapshotOptions.CheckEveryMinutes"/> minutos revisa qué canales tuyos
/// llevan más de <see cref="SnapshotOptions.IntervalHours"/> horas sin sincronizar y los
/// sincroniza. Cada sincronización guarda una foto (snapshot) del canal y de cada video.
/// Si apagas la PC no pasa nada: al volver a arrancar, sincroniza lo que esté pendiente.
/// </summary>
public class SnapshotWorker(
    IServiceScopeFactory scopeFactory,
    SnapshotStatus status,
    IOptions<SnapshotOptions> options,
    ILogger<SnapshotWorker> logger) : BackgroundService
{
    private readonly SnapshotOptions _opt = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        status.Update(s => s with { Enabled = _opt.Enabled, IntervalHours = _opt.IntervalHours });
        if (!_opt.Enabled)
        {
            logger.LogInformation("Sincronización automática desactivada (Snapshots:Enabled = false)");
            return;
        }

        try
        {
            await Task.Delay(TimeSpan.FromSeconds(_opt.StartupDelaySeconds), stoppingToken);

            var every = TimeSpan.FromMinutes(Math.Max(_opt.CheckEveryMinutes, 1));
            using var timer = new PeriodicTimer(every);
            do
            {
                await SyncDueChannelsAsync(stoppingToken);
                status.Update(s => s with { NextCheckAt = DateTime.UtcNow + every });
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // La API se está apagando
        }
    }

    private async Task SyncDueChannelsAsync(CancellationToken ct)
    {
        // El worker es singleton y el DbContext es scoped: hay que crear un scope por vuelta
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var sync = scope.ServiceProvider.GetRequiredService<IChannelSyncService>();

        var dueBefore = DateTime.UtcNow.AddHours(-_opt.IntervalHours);
        var due = await db.Channels.AsNoTracking()
            .Where(c => c.IsOwned && (c.LastSyncedAt == null || c.LastSyncedAt <= dueBefore))
            .Select(c => new { c.YouTubeChannelId, c.Title })
            .ToListAsync(ct);

        var synced = 0;
        foreach (var channel in due)
        {
            try
            {
                await sync.SyncChannelAsync(new SyncChannelRequest(channel.YouTubeChannelId, IsOwned: true), ct);
                synced++;
                logger.LogInformation("Sincronización automática de {Title} completada", channel.Title);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Falló la sincronización automática de {Title}", channel.Title);
                status.Update(s => s with { LastError = $"{channel.Title}: {ex.Message}", LastErrorAt = DateTime.UtcNow });
            }
        }

        var now = DateTime.UtcNow;
        status.Update(s => s with
        {
            LastCheckAt = now,
            LastSyncAt = synced > 0 ? now : s.LastSyncAt,
            ChannelsSyncedLastRun = synced
        });
    }
}