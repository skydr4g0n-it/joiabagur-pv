using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <summary>
/// Normalizes catalog text for vocabulary matching (case-, accent-, punctuation-insensitive).
/// </summary>
public static partial class CatalogTextNormalizer
{
    public static string Fold(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var stripped = new StringBuilder();
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                stripped.Append(ch);
            }
        }

        var folded = NonAlnumRegex().Replace(
            stripped.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant(),
            " ");
        return string.Join(' ', folded.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    public static string Haystack(string? name, string? description)
    {
        var joined = $"{name ?? string.Empty} {description ?? string.Empty}".Trim();
        return $" {Fold(joined)} ";
    }

    [GeneratedRegex(@"[^\p{L}\p{Nd}]+")]
    private static partial Regex NonAlnumRegex();
}