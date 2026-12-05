using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace SmartPantry.PreferenceAlerts;

public sealed record PreferenceAlertResult(
    PreferenceAlertStatus Status,
    IReadOnlyList<string> MatchedAllergens,
    IReadOnlyList<string> MatchedIngredients);

public static class PreferenceAlertRules
{
    private static readonly Regex LanguagePrefix = new("^[a-z]{2,3}:", RegexOptions.Compiled);
    private static readonly Regex NonAlphanumeric = new("[^a-z0-9]+", RegexOptions.Compiled);

    /// <summary>
    /// Compara lo que trae el producto con lo que la persona vigila.
    /// Devuelve null si la persona no vigila nada (no hay nada que avisar).
    /// Una lista nula o vacía del producto significa "no informado".
    /// Una coincidencia siempre gana; "sin coincidencia" solo si los datos necesarios están.
    /// </summary>
    public static PreferenceAlertResult? Evaluate(
        IEnumerable<string>? productAllergens,
        IEnumerable<string>? productIngredients,
        IEnumerable<string>? watchedAllergens,
        IEnumerable<string>? watchedIngredients)
    {
        var allergens = Clean(productAllergens);
        var ingredients = Clean(productIngredients);
        var watchedAllergenList = Clean(watchedAllergens);
        var watchedIngredientTokens = Clean(watchedIngredients)
            .Select(Tokenize)
            .Where(tokens => tokens.Length > 0)
            .ToList();

        if (watchedAllergenList.Count == 0 && watchedIngredientTokens.Count == 0)
        {
            return null;
        }

        var matchedAllergens = allergens
            .Where(a => watchedAllergenList.Contains(a, StringComparer.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var matchedIngredients = ingredients
            .Where(tag =>
            {
                var tokens = Tokenize(tag);
                return watchedIngredientTokens.Any(watched => ContainsSequence(tokens, watched));
            })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (matchedAllergens.Count > 0 || matchedIngredients.Count > 0)
        {
            return new PreferenceAlertResult(PreferenceAlertStatus.Match, matchedAllergens, matchedIngredients);
        }

        var missingAllergens = watchedAllergenList.Count > 0 && allergens.Count == 0;
        var missingIngredients = watchedIngredientTokens.Count > 0 && ingredients.Count == 0;

        var status = missingAllergens || missingIngredients
            ? PreferenceAlertStatus.NotVerifiable
            : PreferenceAlertStatus.NoMatchFound;

        return new PreferenceAlertResult(status, matchedAllergens, matchedIngredients);
    }

    // "en:Skimmed-Milk-Powder" o "Leche entera" -> ["skimmed", "milk", "powder"] / ["leche", "entera"]
    private static string[] Tokenize(string value)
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

    // Palabras completas y consecutivas: "milk" está en "skimmed milk powder", "nut" no está en "coconut".
    private static bool ContainsSequence(string[] source, string[] sequence)
    {
        for (var i = 0; i + sequence.Length <= source.Length; i++)
        {
            var found = true;
            for (var j = 0; j < sequence.Length; j++)
            {
                if (source[i + j] != sequence[j])
                {
                    found = false;
                    break;
                }
            }

            if (found)
            {
                return true;
            }
        }

        return false;
    }

    private static List<string> Clean(IEnumerable<string>? values) =>
        (values ?? Enumerable.Empty<string>())
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v.Trim())
            .ToList();
}