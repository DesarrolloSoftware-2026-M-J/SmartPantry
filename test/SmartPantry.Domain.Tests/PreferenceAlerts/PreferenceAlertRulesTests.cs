using System;
using Shouldly;
using Xunit;

namespace SmartPantry.PreferenceAlerts;

public class PreferenceAlertRulesTests
{
    [Fact]
    public void Nothing_watched_returns_null()
    {
        PreferenceAlertRules.Evaluate(new[] { "en:milk" }, new[] { "en:sugar" }, null, Array.Empty<string>())
            .ShouldBeNull();
    }

    [Fact]
    public void Watched_allergen_present_is_a_match()
    {
        var result = PreferenceAlertRules.Evaluate(
            new[] { "en:milk", "en:gluten" }, null, new[] { "en:milk" }, null);

        result!.Status.ShouldBe(PreferenceAlertStatus.Match);
        result.MatchedAllergens.ShouldBe(new[] { "en:milk" });
    }

    [Fact]
    public void Match_is_reported_even_if_other_data_is_missing()
    {
        // Vigila alérgeno e ingrediente; el producto trae el alérgeno pero no ingredientes.
        var result = PreferenceAlertRules.Evaluate(
            new[] { "en:milk" }, null, new[] { "en:milk" }, new[] { "sugar" });

        result!.Status.ShouldBe(PreferenceAlertStatus.Match);
    }

    [Fact]
    public void Ingredient_matches_by_whole_word()
    {
        var result = PreferenceAlertRules.Evaluate(
            null, new[] { "en:skimmed-milk-powder" }, null, new[] { "milk" });

        result!.Status.ShouldBe(PreferenceAlertStatus.Match);
        result.MatchedIngredients.ShouldBe(new[] { "en:skimmed-milk-powder" });
    }

    [Fact]
    public void Ingredient_does_not_match_inside_another_word()
    {
        var result = PreferenceAlertRules.Evaluate(
            null, new[] { "en:coconut" }, null, new[] { "nut" });

        result!.Status.ShouldBe(PreferenceAlertStatus.NoMatchFound);
    }

    [Fact]
    public void Ingredient_comparison_ignores_case_and_accents()
    {
        var result = PreferenceAlertRules.Evaluate(
            null, new[] { "es:harina-de-trigo" }, null, new[] { "Harína" });

        result!.Status.ShouldBe(PreferenceAlertStatus.Match);
    }

    [Fact]
    public void Null_allergens_make_it_not_verifiable()
    {
        var result = PreferenceAlertRules.Evaluate(
            null, new[] { "en:sugar" }, new[] { "en:milk" }, null);

        result!.Status.ShouldBe(PreferenceAlertStatus.NotVerifiable);
    }

    [Fact]
    public void Empty_allergens_make_it_not_verifiable()
    {
        var result = PreferenceAlertRules.Evaluate(
            Array.Empty<string>(), new[] { "en:sugar" }, new[] { "en:milk" }, null);

        result!.Status.ShouldBe(PreferenceAlertStatus.NotVerifiable);
    }

    [Fact]
    public void Missing_ingredients_make_it_not_verifiable_when_ingredients_are_watched()
    {
        var result = PreferenceAlertRules.Evaluate(
            new[] { "en:gluten" }, null, new[] { "en:milk" }, new[] { "sugar" });

        result!.Status.ShouldBe(PreferenceAlertStatus.NotVerifiable);
    }

    [Fact]
    public void Missing_ingredients_do_not_matter_if_only_allergens_are_watched()
    {
        var result = PreferenceAlertRules.Evaluate(
            new[] { "en:gluten" }, null, new[] { "en:milk" }, null);

        result!.Status.ShouldBe(PreferenceAlertStatus.NoMatchFound);
    }

    [Fact]
    public void Complete_data_without_coincidence_is_no_match_found()
    {
        var result = PreferenceAlertRules.Evaluate(
            new[] { "en:gluten" }, new[] { "en:wheat-flour" }, new[] { "en:milk" }, new[] { "sugar" });

        result!.Status.ShouldBe(PreferenceAlertStatus.NoMatchFound);
        result.MatchedAllergens.ShouldBeEmpty();
        result.MatchedIngredients.ShouldBeEmpty();
    }
}