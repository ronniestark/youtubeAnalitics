using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace YouTubeStats.Api.Services;

/// <summary>Utilidades simples para sacar palabras clave de títulos y tags.</summary>
public static partial class TextAnalysis
{
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        // español
        "el","la","los","las","un","una","unos","unas","de","del","al","a","en","y","o","que","con","por","para",
        "es","mi","tu","su","se","lo","como","mas","pero","sin","este","esta","esto","eso","ya","no","si","me","te",
        "le","les","nos","muy","todo","todos","asi","cuando","porque","hay","ser","fue","son","hoy","vs",
        // inglés
        "the","a","an","of","to","in","and","or","for","on","with","is","my","your","this","that","it","you","i",
        "how","what","why","at","be","are","from","by","we","me","do","so",
        // ruido típico de YouTube
        "shorts","short","video","videos","viral","parte","part","fyp","subscribe","suscribete"
    };

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex WordRegex();

    public static IEnumerable<string> ExtractKeywords(string title, IEnumerable<string>? tags = null)
    {
        var words = WordRegex().Matches(RemoveAccents(title.ToLowerInvariant()))
            .Select(m => m.Value)
            .Where(w => w.Length >= 3 && !StopWords.Contains(w) && !w.All(char.IsDigit));

        var tagWords = (tags ?? Enumerable.Empty<string>())
            .Select(t => RemoveAccents(t.ToLowerInvariant().Trim()))
            .Where(t => t.Length >= 3 && !StopWords.Contains(t));

        return words.Concat(tagWords).Distinct();
    }

    public static IEnumerable<string> ExtractHashtags(string? text) =>
        string.IsNullOrEmpty(text)
            ? Enumerable.Empty<string>()
            : Regex.Matches(text, @"#[\p{L}\p{N}_]+").Select(m => m.Value.ToLowerInvariant()).Distinct();

    public static string RemoveAccents(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}