using System;
using Shouldly;
using Xunit;

namespace SmartPantry.PreferenceAlerts;

/// <summary>
/// Casos reales de Open Food Facts (capturados el 7/12/2026) con resultado esperado.
/// Si un cambio futuro en la regla o en el diccionario rompe un caso conocido, falla acá.
/// </summary>
public class PreferenceAlertRegressionTests
{
    private sealed record RealProduct(string Name, string[] Allergens, string[] Ingredients);

    private static readonly RealProduct Nutella = new(
        "Nutella (3017620422003)",
        new[] { "en:milk", "en:nuts", "en:soybeans" },
        new[]
        {
            "en:sugar", "en:disaccharide", "en:added-sugar", "en:palm-oil",
            "en:palm-oil-and-fat", "en:vegetable-oil-and-fat", "en:oil-and-fat"
        });

    private static readonly RealProduct SlendierRice = new(
        "Slendier Rice (9346976000417)",
        Array.Empty<string>(),
        new[] { "en:filtered-water", "en:water", "es:harina-de-konjac" });

    private static readonly RealProduct CocaCola = new(
        "Coca-Cola Original (5449000000996)",
        Array.Empty<string>(),
        new[]
        {
            "en:Agua carbonatada", "en:azúcar", "en:colorante", "en:acidulante",
            "en:aromas naturales", "en:e150d", "en:ácido fosfórico", "en:contiene cafeína"
        });

    private static readonly RealProduct Prince = new(
        "Prince (7622210449283)",
        new[] { "en:eggs", "en:gluten", "en:milk", "en:soybeans" },
        new[]
        {
            "en:cereal", "en:sugar", "en:disaccharide", "en:added-sugar", "en:vegetable-oil",
            "en:vegetable-oil-and-fat", "en:oil-and-fat", "en:fat-reduced-cocoa-powder",
            "en:cocoa-powder", "en:fat-reduced-cocoa", "en:cocoa", "en:plant", "en:glucose-syrup",
            "en:glucose", "en:monosaccharide", "en:wheat-starch", "en:starch", "en:e503", "en:e500",
            "en:soya-lecithin", "en:e322i", "en:e322", "en:salt", "en:skimmed-milk-powder",
            "en:milk-powder", "en:dairy", "en:whey-permeate", "en:whey", "en:flavouring",
            "en:wheat-flour", "en:cereal-flour", "en:wheat", "en:flour", "en:whole-wheat-flour",
            "en:wholemeal-flour", "en:palm-oil", "en:palm-oil-and-fat", "en:colza-oil", "en:rapeseed-oil"
        });

    private static readonly RealProduct Spaghetti = new(
        "Barilla Spaghetti N5 (8076800195057)",
        new[] { "en:gluten" },
        new[] { "en:durum-wheat-semolina-pasta", "en:pasta", "en:dough" });

    private static void AssertMatches(RealProduct product, string preference, string expectedTagsCsv)
    {
        var result = PreferenceAlertRules.Evaluate(
            product.Allergens, product.Ingredients, null, new[] { preference });

        result.ShouldNotBeNull(product.Name);
        result.Status.ShouldBe(PreferenceAlertStatus.Match, $"{product.Name} con '{preference}'");
        result.MatchedIngredients.ShouldBe(expectedTagsCsv.Split(','), ignoreOrder: true);
    }

    private static void AssertNoMatch(RealProduct product, string preference)
    {
        var result = PreferenceAlertRules.Evaluate(
            product.Allergens, product.Ingredients, null, new[] { preference });

        result.ShouldNotBeNull(product.Name);
        result.Status.ShouldBe(PreferenceAlertStatus.NoMatchFound, $"{product.Name} con '{preference}'");
        result.MatchedIngredients.ShouldBeEmpty();
    }

    // ---------- Nutella ----------

    [Theory]
    [InlineData("azúcar", "en:sugar,en:added-sugar")] // antes del diccionario no coincidía
    [InlineData("azucar", "en:sugar,en:added-sugar")]
    [InlineData("sugar", "en:sugar,en:added-sugar")]
    [InlineData("azúcar añadido", "en:added-sugar")]
    [InlineData("aceite de palma", "en:palm-oil,en:palm-oil-and-fat")]
    [InlineData("aceite", "en:palm-oil,en:palm-oil-and-fat,en:vegetable-oil-and-fat,en:oil-and-fat")]
    public void Nutella_matches(string preference, string expectedTags) =>
        AssertMatches(Nutella, preference, expectedTags);

    [Theory]
    [InlineData("maní")]
    [InlineData("trigo")]
    [InlineData("coco")]
    public void Nutella_does_not_match(string preference) =>
        AssertNoMatch(Nutella, preference);

    [Fact]
    public void Nutella_with_watched_allergen_matches_by_allergen()
    {
        var result = PreferenceAlertRules.Evaluate(
            Nutella.Allergens, Nutella.Ingredients, new[] { "en:milk" }, null);

        result!.Status.ShouldBe(PreferenceAlertStatus.Match);
        result.MatchedAllergens.ShouldBe(new[] { "en:milk" });
    }

    // ---------- Slendier Rice (sin alérgenos informados) ----------

    [Theory]
    [InlineData("harina", "es:harina-de-konjac")]
    [InlineData("water", "en:filtered-water,en:water")] // fuera del diccionario: igual que antes
    public void Rice_matches(string preference, string expectedTags) =>
        AssertMatches(SlendierRice, preference, expectedTags);

    [Theory]
    [InlineData("harina de trigo")] // la harina de konjac no es harina de trigo
    [InlineData("wheat flour")]
    [InlineData("azúcar")]
    public void Rice_does_not_match(string preference) =>
        AssertNoMatch(SlendierRice, preference);

    [Fact]
    public void Rice_without_allergen_data_is_not_verifiable_when_an_allergen_is_watched()
    {
        var result = PreferenceAlertRules.Evaluate(
            SlendierRice.Allergens, SlendierRice.Ingredients,
            new[] { "en:gluten" }, new[] { "harina de trigo" });

        result!.Status.ShouldBe(PreferenceAlertStatus.NotVerifiable);
    }

    // ---------- Coca-Cola (etiquetas en español con prefijo en:) ----------

    [Theory]
    [InlineData("azúcar", "en:azúcar")]
    [InlineData("sugar", "en:azúcar")] // antes del diccionario no coincidía
    [InlineData("colorante", "en:colorante")]
    [InlineData("colour", "en:colorante")]
    [InlineData("agua", "en:Agua carbonatada")] // fuera del diccionario: igual que antes
    public void CocaCola_matches(string preference, string expectedTags) =>
        AssertMatches(CocaCola, preference, expectedTags);

    [Theory]
    [InlineData("café")] // "cafeína" no es "café": palabras completas
    [InlineData("coffee")]
    [InlineData("huevo")]
    public void CocaCola_does_not_match(string preference) =>
        AssertNoMatch(CocaCola, preference);

    // ---------- Prince (muchas etiquetas) ----------

    [Theory]
    [InlineData("trigo", "en:wheat-starch,en:wheat-flour,en:wheat,en:whole-wheat-flour")]
    [InlineData("harina de trigo", "en:wheat-flour,en:whole-wheat-flour")]
    [InlineData("leche en polvo", "en:skimmed-milk-powder,en:milk-powder")]
    [InlineData("suero de leche", "en:whey-permeate,en:whey")]
    [InlineData("lecitina de soja", "en:soya-lecithin")]
    [InlineData("cacao", "en:fat-reduced-cocoa-powder,en:cocoa-powder,en:fat-reduced-cocoa,en:cocoa")]
    [InlineData("jarabe de glucosa", "en:glucose-syrup")]
    [InlineData("aceite de colza", "en:colza-oil,en:rapeseed-oil")]
    [InlineData("sal", "en:salt")]
    [InlineData("azúcar", "en:sugar,en:added-sugar")]
    public void Prince_matches(string preference, string expectedTags) =>
        AssertMatches(Prince, preference, expectedTags);

    [Theory]
    [InlineData("maní")]
    [InlineData("pescado")]
    public void Prince_does_not_match(string preference) =>
        AssertNoMatch(Prince, preference);

    [Fact]
    public void Prince_with_watched_allergen_matches_by_allergen()
    {
        var result = PreferenceAlertRules.Evaluate(
            Prince.Allergens, Prince.Ingredients, new[] { "en:eggs" }, null);

        result!.Status.ShouldBe(PreferenceAlertStatus.Match);
        result.MatchedAllergens.ShouldBe(new[] { "en:eggs" });
    }

    // ---------- Barilla Spaghetti ----------

    [Theory]
    [InlineData("pasta", "en:durum-wheat-semolina-pasta,en:pasta")]
    [InlineData("trigo", "en:durum-wheat-semolina-pasta")] // antes del diccionario no coincidía
    [InlineData("sémola", "en:durum-wheat-semolina-pasta")]
    public void Spaghetti_matches(string preference, string expectedTags) =>
        AssertMatches(Spaghetti, preference, expectedTags);

    [Theory]
    [InlineData("harina de trigo")] // no figura harina entre sus ingredientes
    [InlineData("huevo")]
    [InlineData("leche")]
    public void Spaghetti_does_not_match(string preference) =>
        AssertNoMatch(Spaghetti, preference);
}