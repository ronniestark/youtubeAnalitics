namespace YouTubeStats.Api.Options;

/// <summary>
/// Sincronización automática: cada cierto tiempo vuelve a leer TUS canales (IsOwned = true)
/// y guarda una foto de sus estadísticas. Con esas fotos se calculan "En crecimiento" y "Muertos".
/// Cuesta unas 3 unidades de cuota por cada 50 videos; la cuota gratis es de 10.000 al día.
/// Se lee de la sección "Snapshots" de appsettings.json.
/// </summary>
public class SnapshotOptions
{
    public const string SectionName = "Snapshots";

    public bool Enabled { get; set; } = true;

    /// <summary>Horas entre una foto y la siguiente para cada canal.</summary>
    public double IntervalHours { get; set; } = 6;

    /// <summary>Cada cuántos minutos revisa si a algún canal ya le toca sincronizar.</summary>
    public int CheckEveryMinutes { get; set; } = 15;

    /// <summary>Espera al arrancar la API antes de la primera revisión.</summary>
    public int StartupDelaySeconds { get; set; } = 20;
}