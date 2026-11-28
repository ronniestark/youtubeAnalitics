using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace YouTubeStats.Api.Data;

/// <summary>
/// SQL Server no guarda si una fecha es UTC. Al leerla, EF Core la devuelve como
/// DateTimeKind.Unspecified y el JSON sale sin la "Z" final ("2026-11-27T03:04:24"),
/// así que el navegador la toma como hora local y todo queda corrido varias horas.
/// Este conversor marca como UTC cada fecha que se lee (y pasa a UTC las que se guardan en hora local).
/// </summary>
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
    v => DateTime.SpecifyKind(v, DateTimeKind.Utc));