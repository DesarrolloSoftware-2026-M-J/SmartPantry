using System.Threading.Tasks;
using NSubstitute;
using SmartPantry.PreferenceAlerts;
using Xunit;

namespace SmartPantry.ProductLookup;

public class ProductLookupAppService_Detail_Tests
{
    private readonly IExternalProductCatalogClient _catalog;
    private readonly ProductLookupAppService _appService;

    public ProductLookupAppService_Detail_Tests()
    {
        _catalog = Substitute.For<IExternalProductCatalogClient>();
        _appService = new ProductLookupAppService(_catalog, Substitute.For<IPreferenceAlertCalculator>());
    }

    [Fact]
    public async Task Debe_devolver_el_detalle_completo_con_el_origen()
    {
        _catalog.GetByBarcodeAsync("3017620422003").Returns(
            Task.FromResult<ExternalProductDto?>(new ExternalProductDto
            {
                Barcode = "3017620422003",
                Name = "Nutella",
                Brand = "Ferrero",
                ImageUrl = "https://example.com/n.jpg",
                Categories = new() { "spreads" },
                Ingredients = new() { "sugar", "palm-oil" },
                Allergens = new() { "milk", "nuts" },
                NutriScore = "E",
                Nova = 4
            }));

        var result = await _appService.GetByBarcodeAsync(
            new BarcodeLookupInputDto { Barcode = "3017620422003" });

        Assert.Equal(ProductLookupStatus.Found, result.Status);
        Assert.Equal(new[] { "spreads" }, result.Categories);
        Assert.Equal(new[] { "sugar", "palm-oil" }, result.Ingredients);
        Assert.Equal(new[] { "milk", "nuts" }, result.Allergens);
        Assert.Equal("E", result.NutriScore);
        Assert.Equal(4, result.Nova);
        Assert.Equal(ProductSources.OpenFoodFacts, result.Source);
    }

    [Fact]
    public async Task Debe_devolver_listas_vacias_y_nulos_cuando_el_proveedor_no_informa()
    {
        _catalog.GetByBarcodeAsync("7790000000017").Returns(
            Task.FromResult<ExternalProductDto?>(new ExternalProductDto { Barcode = "7790000000017" }));

        var result = await _appService.GetByBarcodeAsync(
            new BarcodeLookupInputDto { Barcode = "7790000000017" });

        Assert.Equal(ProductLookupStatus.Found, result.Status);
        Assert.Empty(result.Categories);
        Assert.Empty(result.Ingredients);
        Assert.Empty(result.Allergens);
        Assert.Null(result.NutriScore);
        Assert.Null(result.Nova);
        Assert.Equal(ProductSources.OpenFoodFacts, result.Source);
    }

    [Fact]
    public async Task Debe_devolver_NotFound_sin_datos_de_detalle()
    {
        _catalog.GetByBarcodeAsync("0000000000000").Returns(
            Task.FromResult<ExternalProductDto?>(null));

        var result = await _appService.GetByBarcodeAsync(
            new BarcodeLookupInputDto { Barcode = "0000000000000" });

        Assert.Equal(ProductLookupStatus.NotFound, result.Status);
        Assert.Empty(result.Categories);
        Assert.Empty(result.Allergens);
        Assert.Null(result.Source);
    }
}
