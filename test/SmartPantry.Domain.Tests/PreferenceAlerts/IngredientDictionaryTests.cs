using System.Linq;
using Shouldly;
using Xunit;

namespace SmartPantry.PreferenceAlerts;

public class IngredientDictionaryTests
{
    [Fact]
    public void Dictionary_has_at_least_100_terms()
    {
        IngredientDictionary.SpanishTerms.Count.ShouldBeGreaterThanOrEqualTo(100);
        IngredientDictionary.EnglishTerms.Count.ShouldBe(IngredientDictionary.SpanishTerms.Count);
    }

    [Fact]
    public void Every_spanish_term_maps_back_to_itself()
    {
        // Si una forma aparece en dos entradas, gana la primera y esta prueba falla:
        // sirve para detectar duplicados al ampliar el diccionario.
        var broken = IngredientDictionary.SpanishTerms
            .Where(term => IngredientDictionary.ToSpanish(term) != term)
            .ToList();

        broken.ShouldBeEmpty();
    }

    [Fact]
    public void Every_english_term_has_a_spanish_name()
    {
        var withoutName = IngredientDictionary.EnglishTerms
            .Where(term => IngredientDictionary.ToSpanish(term) == null)
            .ToList();

        withoutName.ShouldBeEmpty();
    }

    [Fact]
    public void Expand_includes_the_original_and_its_equivalents()
    {
        var forms = IngredientDictionary.Expand("Leche")
            .Select(tokens => string.Join(' ', tokens))
            .ToList();

        forms.ShouldContain("leche");
        forms.ShouldContain("milk");
        forms.ShouldContain("milks");
    }

    [Fact]
    public void Expand_of_unknown_term_only_returns_the_original()
    {
        var forms = IngredientDictionary.Expand("Jengibre fresco");

        forms.Count.ShouldBe(1);
        string.Join(' ', forms[0]).ShouldBe("jengibre fresco");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Expand_of_empty_text_returns_nothing(string? text)
    {
        IngredientDictionary.Expand(text).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("en:milk", "leche")]
    [InlineData("en:peanuts", "maní")]
    [InlineData("en:added-sugar", "azúcar añadido")]
    [InlineData("en:wheat-flour", "harina de trigo")]
    [InlineData("EN:Sugar", "azúcar")]
    public void ToSpanish_translates_known_tags(string tag, string expected)
    {
        IngredientDictionary.ToSpanish(tag).ShouldBe(expected);
    }

    [Theory]
    [InlineData("en:ginger")]
    [InlineData("en:skimmed-milk-powder-and-more")]
    [InlineData("")]
    [InlineData(null)]
    public void ToSpanish_returns_null_for_unknown_tags(string? tag)
    {
        IngredientDictionary.ToSpanish(tag).ShouldBeNull();
    }
}