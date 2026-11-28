using System.Globalization;
using System.Text.Json;

namespace YouTubeStats.Api.Services.YouTube;

/// <summary>
/// Parámetros de reports.query. Ejemplo "suscriptores por video":
/// metrics=views,subscribersGained,subscribersLost &amp; dimensions=video &amp; sort=-views &amp; maxResults=200
/// </summary>
public record AnalyticsQuery(
    DateOnly StartDate,
    DateOnly EndDate,
    string Metrics,
    string? Dimensions = null,
    string? Sort = null,
    int? MaxResults = null,
    string? Filters = null);

/// <summary>
/// YouTube Analytics responde una tabla: "columnHeaders" con el nombre de cada columna
/// y "rows" con los valores en ese mismo orden, por ejemplo ["dQw4w9WgXcQ", 1520, 12, 1].
/// </summary>
public class AnalyticsReport
{
    public List<AnalyticsColumnHeader> ColumnHeaders { get; set; } = new();
    public List<List<JsonElement>>? Rows { get; set; }

    public IEnumerable<AnalyticsRow> Read()
    {
        var index = ColumnHeaders
            .Select((c, i) => (c.Name, i))
            .ToDictionary(x => x.Name, x => x.i, StringComparer.OrdinalIgnoreCase);
        return (Rows ?? []).Select(values => new AnalyticsRow(index, values));
    }
}

public class AnalyticsColumnHeader
{
    public string Name { get; set; } = string.Empty;
    public string ColumnType { get; set; } = string.Empty;   // DIMENSION o METRIC
    public string DataType { get; set; } = string.Empty;     // STRING, INTEGER, FLOAT...
}

/// <summary>Una fila del informe; se leen los valores por nombre de columna.</summary>
public class AnalyticsRow(IReadOnlyDictionary<string, int> index, List<JsonElement> values)
{
    public string GetString(string column) =>
        index.TryGetValue(column, out var i) && i < values.Count
            ? values[i].ValueKind == JsonValueKind.String ? values[i].GetString() ?? "" : values[i].ToString()
            : "";

    public double GetDouble(string column)
    {
        if (!index.TryGetValue(column, out var i) || i >= values.Count) return 0;
        var v = values[i];
        if (v.ValueKind == JsonValueKind.Number) return v.GetDouble();
        return double.TryParse(v.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0;
    }

    public long GetLong(string column) => (long)Math.Round(GetDouble(column));
}