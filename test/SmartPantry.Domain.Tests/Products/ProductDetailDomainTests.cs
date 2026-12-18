using System;
using Shouldly;
using Xunit;

namespace SmartPantry.Products;

public class ProductDetailDomainTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Una_marca_vacia_se_guarda_como_nula(string? brand)
    {
        var product = new Product(Guid.NewGuid(), "Arroz", brand, "7790000000017");

        product.Brand.ShouldBeNull();
    }

    [Fact]
    public void El_nombre_sigue_siendo_obligatorio_aunque_no_haya_marca()
    {
        Assert.Throws<ArgumentException>(() => new Product(Guid.NewGuid(), " ", null, "7790000000017"));
    }

    [Fact]
    public void Ingredientes_y_alergenos_se_normalizan()
    {
        var product = new Product(
            Guid.NewGuid(), "Nutella", "Ferrero", "3017620422003",
            new[] { "EN:Sugar", " en:sugar ", "", "en:palm-oil" },
            new[] { "en:milk" });

        product.Ingredients.ShouldBe(new[] { "en:sugar", "en:palm-oil" });
        product.Allergens.ShouldBe(new[] { "en:milk" });
    }

    [Fact]
    public void Listas_vacias_o_nulas_quedan_nulas_porque_no_se_informaron()
    {
        var product = new Product(Guid.NewGuid(), "Arroz", null, "7790000000017", new string[0], null);

        product.Ingredients.ShouldBeNull();
        product.Allergens.ShouldBeNull();
    }
}