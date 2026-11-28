namespace YouTubeStats.Api.Services;

/// <summary>Cálculos estadísticos pequeños que usan varios servicios.</summary>
public static class Stats
{
    /// <summary>
    /// Mediana: el valor del medio. En YouTube es más honesta que el promedio,
    /// porque un solo video viral sube mucho el promedio y la mediana no.
    /// </summary>
    public static double Median(IEnumerable<double> values)
    {
        var sorted = values.OrderBy(v => v).ToArray();
        if (sorted.Length == 0) return 0;
        var mid = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
    }

    /// <summary>Se queda con unos pocos puntos repartidos (siempre incluye el último) para las mini gráficas.</summary>
    public static List<T> Downsample<T>(IReadOnlyList<T> items, int maxPoints)
    {
        if (items.Count <= maxPoints) return items.ToList();
        var result = new List<T>(maxPoints);
        var step = (items.Count - 1) / (double)(maxPoints - 1);
        for (var i = 0; i < maxPoints; i++)
            result.Add(items[(int)Math.Round(i * step)]);
        return result;
    }
}