using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartPantry.PreferenceAlerts;

public sealed record PreferenceAlertResult(
    PreferenceAlertStatus Status,
    IReadOnlyList<string> MatchedAllergens,
    IReadOnlyList<string> MatchedIngredients);

public static class PreferenceAlertRules
{
    /// <summary>
    /// Compara lo que trae el producto con lo que la persona vigila.
    /// Devuelve null si la persona no vigila nada (no hay nada que avisar).
    /// Una lista nula o vacía del producto significa "no informado".
    /// Una coincidencia siempre gana; "sin coincidencia" solo si los datos necesarios están.
    /// Cada ingrediente vigilado se expande con IngredientDictionary (es/en, singular/plural)
    /// al comparar; lo que no está en el diccionario se compara tal cual.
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

        // Una lista de equivalentes por cada ingrediente vigilado.
        var watchedIngredientGroups = Clean(watchedIngredients)
            .Select(value => IngredientDictionary.Expand(value))
            .Where(group => group.Count > 0)
            .ToList();

        if (watchedAllergenList.Count == 0 && watchedIngredientGroups.Count == 0)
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
                var tokens = IngredientText.Tokenize(tag);
                return watchedIngredientGroups.Any(group =>
                    group.Any(watched => ContainsSequence(tokens, watched)));
            })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (matchedAllergens.Count > 0 || matchedIngredients.Count > 0)
        {
            return new PreferenceAlertResult(PreferenceAlertStatus.Match, matchedAllergens, matchedIngredients);
        }

        var missingAllergens = watchedAllergenList.Count > 0 && allergens.Count == 0;
        var missingIngredients = watchedIngredientGroups.Count > 0 && ingredients.Count == 0;

        var status = missingAllergens || missingIngredients
            ? PreferenceAlertStatus.NotVerifiable
            : PreferenceAlertStatus.NoMatchFound;

        return new PreferenceAlertResult(status, matchedAllergens, matchedIngredients);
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