using Microsoft.EntityFrameworkCore;
using YouTubeStats.Api.Data;
using YouTubeStats.Api.Dtos;
using YouTubeStats.Api.Models;

namespace YouTubeStats.Api.Services;

/// <summary>
/// Motor de recomendaciones basado en reglas (versión 1).
/// Compara TU canal (últimos 90 días) con los Shorts virales guardados (últimos 14 días).
/// Más adelante se puede añadir un modelo de IA que reciba este mismo resumen y redacte ideas.
/// </summary>
public class RecommendationService(AppDbContext db, ILogger<RecommendationService> logger) : IRecommendationService
{
    private const int ChannelDays = 90;
    private const int ViralDays = 14;

    private static readonly (int Min, int Max, string Label)[] DurationBuckets =
    [
        (1, 15, "1–15 s"), (16, 30, "16–30 s"), (31, 60, "31–60 s"), (61, 180, "61–180 s")
    ];

    public async Task<List<RecommendationDto>> GenerateAsync(int channelId, CancellationToken ct = default)
    {
        var channel = await db.Channels.FirstOrDefaultAsync(c => c.Id == channelId, ct)
                      ?? throw new KeyNotFoundException($"Canal {channelId} no existe. Sincronízalo primero.");

        var since = DateTime.UtcNow.AddDays(-ChannelDays);
        var mine = await db.Videos.AsNoTracking()
            .Where(v => v.ChannelId == channelId && v.PublishedAt >= since)
            .ToListAsync(ct);

        var viralSince = DateTime.UtcNow.AddDays(-ViralDays);
        var viral = await db.Videos.AsNoTracking()
            .Where(v => v.Source == VideoSource.ViralSearch && v.IsShort && v.PublishedAt >= viralSince)
            .OrderByDescending(v => v.ViewCount)
            .Take(200)
            .ToListAsync(ct);

        var myShorts = mine.Where(v => v.IsShort).ToList();
        var myLongs = mine.Where(v => !v.IsShort).ToList();

        var batch = Guid.NewGuid();
        var recs = new List<ContentRecommendation>();
        void Add(RecommendationType t, string title, string detail, string basedOn) =>
            recs.Add(new ContentRecommendation
            {
                ChannelId = channelId, Type = t, Title = title, Detail = detail, BasedOn = basedOn, BatchId = batch
            });

        if (mine.Count == 0)
        {
            Add(RecommendationType.Consejo, "Sin datos recientes",
                $"No hay videos de los últimos {ChannelDays} días. Sincroniza el canal o publica contenido nuevo para poder analizarlo.",
                "Sincronización del canal");
        }

        // 1) Shorts vs videos largos
        if (myShorts.Count >= 3 && myLongs.Count >= 3)
        {
            var s = myShorts.Average(v => v.ViewsPerDay);
            var l = myLongs.Average(v => v.ViewsPerDay);
            var (better, worse, ratio) = s >= l ? ("Shorts", "videos largos", s / Math.Max(l, 1)) : ("videos largos", "Shorts", l / Math.Max(s, 1));
            if (ratio >= 1.5)
                Add(RecommendationType.Consejo, $"Tus {better} rinden {ratio:0.#}x más",
                    $"En promedio tus {better} consiguen {ratio:0.#} veces más vistas por día que tus {worse}. Considera darles más peso en tu calendario.",
                    $"{myShorts.Count} Shorts y {myLongs.Count} videos largos de los últimos {ChannelDays} días");
        }

        // 2) Duración ideal de Short
        var myBest = BestDurationBucket(myShorts);
        var viralBest = BestDurationBucket(viral);
        if (viralBest is not null)
        {
            var detail = $"Los Shorts virales recientes que más vistas promedian duran {viralBest.Value.Label}.";
            if (myBest is not null) detail += $" En tu canal, los que mejor funcionan duran {myBest.Value.Label}.";
            Add(RecommendationType.Tendencia, $"Duración que más funciona: {viralBest.Value.Label}", detail,
                $"{viral.Count} Shorts virales de los últimos {ViralDays} días");
        }

        // 3) Mejor horario de publicación
        var slot = AnalyticsService.BestPublishSlots(mine).FirstOrDefault();
        if (slot is not null)
            Add(RecommendationType.Consejo, $"Publica los {DayEs(slot.DayOfWeek)} a las {slot.HourUtc:00}:00 UTC",
                $"Tus videos publicados en ese horario promedian {slot.AvgViews:N0} vistas ({slot.Videos} videos). Prueba concentrar ahí tus estrenos y compara.",
                "Historial de publicación de tu canal");

        // 4) Lo que ya te funciona
        var myKeywords = AnalyticsService.TopKeywords(mine, take: 5);
        if (myKeywords.Count > 0)
            Add(RecommendationType.Consejo, $"Tus temas fuertes: {string.Join(", ", myKeywords.Take(3).Select(k => k.Keyword))}",
                "Estas palabras aparecen en tus videos con más vistas promedio: " +
                string.Join("; ", myKeywords.Select(k => $"\"{k.Keyword}\" ({k.Videos} videos, {k.AvgViews:N0} vistas prom.)")) +
                ". Haz series o continuaciones sobre ellas.",
                "Títulos y tags de tu canal");

        // 5) Ideas a partir de lo viral que tú todavía no cubres
        var myWords = mine.SelectMany(v => TextAnalysis.ExtractKeywords(v.Title, v.Tags)).ToHashSet();
        var viralKeywords = AnalyticsService.TopKeywords(viral, minVideos: 3, take: 30)
            .Where(k => !myWords.Contains(k.Keyword))
            .Take(5)
            .ToList();
        foreach (var k in viralKeywords)
        {
            var examples = viral
                .Where(v => TextAnalysis.ExtractKeywords(v.Title, v.Tags).Contains(k.Keyword))
                .Take(3)
                .Select(v => $"\"{v.Title}\" ({v.ViewCount:N0} vistas)");
            Add(RecommendationType.IdeaContenido, $"Idea: un Short sobre \"{k.Keyword}\"",
                $"Es tendencia: {k.Videos} Shorts virales lo usan con {k.AvgViews:N0} vistas promedio y en tu canal aún no aparece. " +
                $"Ejemplos: {string.Join(" · ", examples)}. Dale tu ángulo propio en vez de copiar.",
                $"Shorts virales de los últimos {ViralDays} días");
        }

        // 6) Hashtags populares
        var hashtags = viral
            .SelectMany(v => TextAnalysis.ExtractHashtags(v.Title + " " + v.Description))
            .Where(h => h is not "#shorts" and not "#short")
            .GroupBy(h => h).OrderByDescending(g => g.Count()).Take(8).Select(g => g.Key).ToList();
        if (hashtags.Count > 0)
            Add(RecommendationType.Tendencia, "Hashtags frecuentes en lo viral",
                $"Los más repetidos: {string.Join(" ", hashtags)}. Usa 2–3 que de verdad describan tu video.",
                $"Títulos y descripciones de {viral.Count} Shorts virales");

        // 7) Engagement frente a lo viral
        if (myShorts.Count >= 3 && viral.Count >= 10)
        {
            var mineEr = myShorts.Average(v => v.EngagementRate);
            var viralEr = viral.Average(v => v.EngagementRate);
            if (mineEr < viralEr * 0.8)
                Add(RecommendationType.Consejo, "Sube la interacción de tus Shorts",
                    $"Tu engagement medio es {mineEr:0.##}% y el de los virales {viralEr:0.##}%. Haz una pregunta concreta al final, " +
                    "fija un comentario y responde en las primeras horas.",
                    "Likes + comentarios / vistas");
        }

        // 8) Frecuencia
        var last30 = mine.Count(v => v.IsShort && v.PublishedAt >= DateTime.UtcNow.AddDays(-30));
        if (last30 < 12)
            Add(RecommendationType.Consejo, "Publica Shorts con más constancia",
                $"Subiste {last30} Shorts en los últimos 30 días. Una meta realista es 3–5 por semana para que el algoritmo tenga más pruebas.",
                "Fechas de publicación");

        // 9) Repetir tu mejor Short
        var top = myShorts.OrderByDescending(v => v.ViewsPerDay).FirstOrDefault();
        if (top is not null && myShorts.Count >= 3)
            Add(RecommendationType.IdeaContenido, "Haz la parte 2 de tu mejor Short",
                $"\"{top.Title}\" es tu Short con mejor ritmo ({top.ViewsPerDay:N0} vistas/día). Una continuación, otra versión " +
                "o una respuesta a sus comentarios suele heredar esa audiencia.",
                "Tus Shorts de los últimos 90 días");

        if (viral.Count == 0)
            Add(RecommendationType.Consejo, "Trae datos de Shorts virales",
                "Aún no hay Shorts virales guardados. Llama a POST /api/shorts/viral/sync con tu nicho para recibir ideas basadas en tendencias.",
                "Base de datos");

        db.ContentRecommendations.AddRange(recs);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Generadas {Count} recomendaciones para el canal {ChannelId}", recs.Count, channelId);

        return recs.Select(RecommendationDto.From).ToList();
    }

    public async Task<List<RecommendationDto>> GetHistoryAsync(int channelId, int take, CancellationToken ct = default)
    {
        var list = await db.ContentRecommendations.AsNoTracking()
            .Where(r => r.ChannelId == channelId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(take)
            .ToListAsync(ct);
        return list.Select(RecommendationDto.From).ToList();
    }

    private static (int Min, int Max, string Label)? BestDurationBucket(List<Video> shorts)
    {
        var best = DurationBuckets
            .Select(b => (Bucket: b, Items: shorts.Where(v => v.DurationSeconds >= b.Min && v.DurationSeconds <= b.Max).ToList()))
            .Where(x => x.Items.Count >= 2)
            .OrderByDescending(x => x.Items.Average(v => v.ViewCount))
            .FirstOrDefault();
        return best.Items is null ? null : best.Bucket;
    }

    private static string DayEs(string day) => day switch
    {
        "Monday" => "lunes", "Tuesday" => "martes", "Wednesday" => "miércoles", "Thursday" => "jueves",
        "Friday" => "viernes", "Saturday" => "sábados", "Sunday" => "domingos", _ => day
    };
}