using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SmartPantry.PreferenceAlerts;

internal static class IngredientText
{
    private static readonly Regex LanguagePrefix = new("^[a-z]{2,3}:", RegexOptions.Compiled);
    private static readonly Regex NonAlphanumeric = new("[^a-z0-9]+", RegexOptions.Compiled);

    // "en:Skimmed-Milk-Powder" o "Leche entera" -> ["skimmed", "milk", "powder"] / ["leche", "entera"]
    public static string[] Tokenize(string value)
    {
        var text = RemoveDiacritics(value.Trim().ToLowerInvariant());
        text = LanguagePrefix.Replace(text, string.Empty);
        text = NonAlphanumeric.Replace(text, " ").Trim();

        return text.Length == 0
            ? Array.Empty<string>()
            : text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    private static string RemoveDiacritics(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}