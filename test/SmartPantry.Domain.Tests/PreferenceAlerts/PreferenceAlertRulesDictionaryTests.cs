using Shouldly;
using Xunit;

namespace SmartPantry.PreferenceAlerts;

public class PreferenceAlertRulesDictionaryTests
{
    private static PreferenceAlertResult? Watch(string preference, params string[] productIngredients) =>
        PreferenceAlertRules.Evaluate(null, productIngredients, null, new[] { preference });

    [Theory]
    [InlineData("leche", "en:milk")]
    [InlineData("Leche", "en:milk")]
    [InlineData("leche", "en:skimmed-milk-powder")]
    [InlineData("harina de trigo", "en:wheat-flour")]
    [InlineData("mani", "en:peanuts")]
    [InlineData("maní", "en:peanuts")]
    [InlineData("peanut", "en:peanuts")]
    [InlineData("peanuts", "en:peanut")]
    [InlineData("maní", "en:peanut")]
    [InlineData("azúcar", "en:sugar")]
    [InlineData("azúcar", "en:added-sugar")]
    [InlineData("huevos", "en:egg")]
    [InlineData("milk", "es:leche")]
    public void Spanish_or_english_preference_matches_the_tag(string preference, string tag)
    {
        var result = Watch(preference, tag);

        result!.Status.ShouldBe(PreferenceAlertStatus.Match);
        result.MatchedIngredients.ShouldBe(new[] { tag });
    }

    [Theory]
    [InlineData("nut", "en:coconut")]
    [InlineData("frutos secos", "en:coconut")]
    [InlineData("sal", "en:salmon")]
    public void Matching_still_requires_whole_words(string preference, string tag)
    {
        Watch(preference, tag)!.Status.ShouldBe(PreferenceAlertStatus.NoMatchFound);
    }

    [Fact]
    public void Term_outside_the_dictionary_still_matches_as_before()
    {
        Watch("jengibre", "es:jengibre")!.Status.ShouldBe(PreferenceAlertStatus.Match);
    }

    [Fact]
    public void Term_outside_the_dictionary_is_not_translated()
    {
        Watch("jengibre", "en:ginger")!.Status.ShouldBe(PreferenceAlertStatus.NoMatchFound);
    }
}