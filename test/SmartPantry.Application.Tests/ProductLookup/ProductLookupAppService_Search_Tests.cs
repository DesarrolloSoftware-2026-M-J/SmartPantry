using System.Threading.Tasks;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SmartPantry.PreferenceAlerts;
using Xunit;

namespace SmartPantry.ProductLookup;

public class ProductLookupAppService_Search_Tests
{
    private readonly IExternalProductCatalogClient _catalog;
    private readonly ProductLookupAppService _appService;

    public ProductLookupAppService_Search_Tests()
    {
        _catalog = Substitute.For<IExternalProductCatalogClient>();
        _appService = new ProductLookupAppService(_catalog, Substitute.For<IPreferenceAlertCalculator>());
    }

    private static ProductSearchInputDto Input(string text, int skipCount = 0, int maxResultCount = 10) =>
        new() { Text = text, SkipCount = skipCount, MaxResultCount = maxResultCount };

    [Fact]
    public async Task Debe_devolver_Found_con_el_total_y_los_resultados()
    {
        _catalog.SearchAsync("arroz", 0, 10).Returns(
            Task.FromResult(new ExternalProductSearchResult
            {
                TotalCount = 25,
                Items = new[]
                {
                    new ExternalProductDto
                    {
                        Barcode = "7790001",
                        Name = "Arroz largo fino",
                        Brand = "Gallo",
                        ImageUrl = "https://example.com/a.jpg"
                    },
                    new ExternalProductDto { Barcode = "7790002", Name = "Arroz integral" }
                }
            }));

        var result = await _appService.GetByTextAsync(Input("arroz"));

        Assert.Equal(ProductLookupStatus.Found, result.Status);
        Assert.Equal(25, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal("7790001", result.Items[0].Barcode);
        Assert.Equal("Arroz largo fino", result.Items[0].Name);
        Assert.Equal("Gallo", result.Items[0].Brand);
        Assert.Equal("https://example.com/a.jpg", result.Items[0].ImageUrl);
    }

    [Fact]
    public async Task Debe_mantener_en_null_los_datos_que_el_proveedor_no_informa()
    {
        _catalog.SearchAsync("arroz", 0, 10).Returns(
            Task.FromResult(new ExternalProductSearchResult
            {
                TotalCount = 1,
                Items = new[] { new ExternalProductDto { Barcode = "7790002" } }
            }));

        var result = await _appService.GetByTextAsync(Input("arroz"));

        Assert.Equal(ProductLookupStatus.Found, result.Status);
        Assert.Single(result.Items);
        Assert.Null(result.Items[0].Name);
        Assert.Null(result.Items[0].Brand);
        Assert.Null(result.Items[0].ImageUrl);
    }

    [Fact]
    public async Task Debe_devolver_NotFound_cuando_no_hay_coincidencias()
    {
        _catalog.SearchAsync("zzzzzz", 0, 10).Returns(
            Task.FromResult(new ExternalProductSearchResult()));

        var result = await _appService.GetByTextAsync(Input("zzzzzz"));

        Assert.Equal(ProductLookupStatus.NotFound, result.Status);
        Assert.Equal(0, result.TotalCount);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Debe_devolver_RateLimited_cuando_se_supera_el_limite_de_consultas()
    {
        _catalog.SearchAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>())
            .ThrowsAsync(new ExternalCatalogRateLimitException());

        var result = await _appService.GetByTextAsync(Input("arroz"));

        Assert.Equal(ProductLookupStatus.RateLimited, result.Status);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Debe_devolver_ServiceUnavailable_cuando_el_proveedor_no_esta_disponible()
    {
        _catalog.SearchAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>())
            .ThrowsAsync(new ExternalCatalogUnavailableException("Proveedor caído"));

        var result = await _appService.GetByTextAsync(Input("arroz"));

        Assert.Equal(ProductLookupStatus.ServiceUnavailable, result.Status);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Debe_pasar_la_paginacion_al_proveedor()
    {
        _catalog.SearchAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>())
            .Returns(Task.FromResult(new ExternalProductSearchResult()));

        await _appService.GetByTextAsync(Input("arroz", skipCount: 20, maxResultCount: 10));

        await _catalog.Received(1).SearchAsync("arroz", 20, 10);
    }

    [Fact]
    public async Task Debe_limitar_el_tamano_de_pagina_al_maximo_permitido()
    {
        _catalog.SearchAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>())
            .Returns(Task.FromResult(new ExternalProductSearchResult()));

        await _appService.GetByTextAsync(Input("arroz", maxResultCount: 500));

        await _catalog.Received(1).SearchAsync("arroz", 0, ProductSearchConsts.MaxPageSize);
    }

    [Fact]
    public async Task Debe_quitar_los_espacios_sobrantes_del_texto()
    {
        _catalog.SearchAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>())
            .Returns(Task.FromResult(new ExternalProductSearchResult()));

        await _appService.GetByTextAsync(Input("  arroz  "));

        await _catalog.Received(1).SearchAsync("arroz", 0, 10);
    }
}