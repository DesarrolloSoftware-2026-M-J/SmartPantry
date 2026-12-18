using System;
using System.Threading.Tasks;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using SmartPantry.PantryItems;
using SmartPantry.ProductLookup;
using SmartPantry.Products;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Modularity;
using Volo.Abp.Validation;
using Xunit;

namespace SmartPantry.ProductSave;

public abstract class ProductSaveAppServiceTests<TModule> : SmartPantryApplicationTestBase<TModule>
    where TModule : IAbpModule
{
    private const string NutellaBarcode = "3017620422003";

    private readonly IProductSaveAppService _service;
    private readonly IExternalProductCatalogClient _catalog;
    private readonly IRepository<Product, Guid> _products;
    private readonly IRepository<PantryItem, Guid> _items;

    protected ProductSaveAppServiceTests()
    {
        _service = GetRequiredService<IProductSaveAppService>();
        _catalog = GetRequiredService<IExternalProductCatalogClient>();
        _products = GetRequiredService<IRepository<Product, Guid>>();
        _items = GetRequiredService<IRepository<PantryItem, Guid>>();
    }

    private static ExternalProductDto Nutella(string? brand = "Ferrero", string? name = "Nutella") => new()
    {
        Barcode = NutellaBarcode,
        Name = name,
        Brand = brand,
        Ingredients = new() { "en:sugar", "en:palm-oil" },
        Allergens = new() { "en:milk", "en:nuts" }
    };

    private void CatalogReturns(ExternalProductDto? product) =>
        _catalog.GetByBarcodeAsync(Arg.Any<string>())
            .Returns(Task.FromResult<ExternalProductDto?>(product));

    private Task<long> CountProductsAsync() =>
        WithUnitOfWorkAsync(() => _products.GetCountAsync());

    [Fact]
    public async Task Debe_guardar_un_producto_nuevo_y_agregarlo_a_la_despensa()
    {
        CatalogReturns(Nutella());

        var item = await _service.SaveAndAddToPantryAsync(new SaveAndAddProductInputDto
        {
            Barcode = NutellaBarcode,
            Quantity = 2m,
            Unit = "unidades"
        });

        item.ProductName.ShouldBe("Nutella");
        item.ProductBrand.ShouldBe("Ferrero");
        item.Status.ShouldBe(PantryItemStatus.Active);
        item.Quantity.ShouldBe(2m);

        var saved = await WithUnitOfWorkAsync(() => _products.GetAsync(x => x.Barcode == NutellaBarcode));
        saved.Ingredients.ShouldBe(new[] { "en:sugar", "en:palm-oil" });
        saved.Allergens.ShouldBe(new[] { "en:milk", "en:nuts" });
    }

    [Fact]
    public async Task No_debe_duplicar_el_producto_y_acepta_dos_items_activos_lotes()
    {
        CatalogReturns(Nutella());

        var first = await _service.SaveAndAddToPantryAsync(new SaveAndAddProductInputDto { Barcode = NutellaBarcode });
        var second = await _service.SaveAndAddToPantryAsync(new SaveAndAddProductInputDto { Barcode = NutellaBarcode });

        second.ProductId.ShouldBe(first.ProductId);
        second.Id.ShouldNotBe(first.Id);
        (await CountProductsAsync()).ShouldBe(1);

        var activeItems = await WithUnitOfWorkAsync(() => _items.CountAsync(x =>
            x.ProductId == first.ProductId && x.Status == PantryItemStatus.Active));
        activeItems.ShouldBe(2);

        // La segunda vez no se vuelve a consultar el catálogo.
        await _catalog.Received(1).GetByBarcodeAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task Debe_guardar_sin_marca_sin_inventarla()
    {
        CatalogReturns(Nutella(brand: null));

        var item = await _service.SaveAndAddToPantryAsync(new SaveAndAddProductInputDto { Barcode = NutellaBarcode });

        item.ProductBrand.ShouldBeNull();
        var saved = await WithUnitOfWorkAsync(() => _products.GetAsync(x => x.Barcode == NutellaBarcode));
        saved.Brand.ShouldBeNull();
    }

    [Fact]
    public async Task Debe_dejar_nulos_los_ingredientes_y_alergenos_que_no_vienen()
    {
        CatalogReturns(new ExternalProductDto { Barcode = NutellaBarcode, Name = "Arroz" });

        await _service.SaveAndAddToPantryAsync(new SaveAndAddProductInputDto { Barcode = NutellaBarcode });

        var saved = await WithUnitOfWorkAsync(() => _products.GetAsync(x => x.Barcode == NutellaBarcode));
        saved.Ingredients.ShouldBeNull();
        saved.Allergens.ShouldBeNull();
    }

    [Fact]
    public async Task Debe_rechazar_un_producto_sin_nombre_y_no_guardar_nada()
    {
        CatalogReturns(Nutella(name: null));

        var exception = await Assert.ThrowsAsync<BusinessException>(() =>
            _service.SaveAndAddToPantryAsync(new SaveAndAddProductInputDto { Barcode = NutellaBarcode }));

        exception.Code.ShouldBe(SmartPantryDomainErrorCodes.ProductNameRequired);
        (await CountProductsAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Debe_informar_cuando_el_producto_no_existe_en_el_catalogo()
    {
        CatalogReturns(null);

        var exception = await Assert.ThrowsAsync<BusinessException>(() =>
            _service.SaveAndAddToPantryAsync(new SaveAndAddProductInputDto { Barcode = NutellaBarcode }));

        exception.Code.ShouldBe(SmartPantryDomainErrorCodes.ProductNotFoundInCatalog);
    }

    [Fact]
    public async Task Debe_informar_el_limite_de_consultas_del_catalogo()
    {
        _catalog.GetByBarcodeAsync(Arg.Any<string>()).ThrowsAsync(new ExternalCatalogRateLimitException());

        var exception = await Assert.ThrowsAsync<BusinessException>(() =>
            _service.SaveAndAddToPantryAsync(new SaveAndAddProductInputDto { Barcode = NutellaBarcode }));

        exception.Code.ShouldBe(SmartPantryDomainErrorCodes.ExternalCatalogRateLimited);
    }

    [Fact]
    public async Task Debe_informar_cuando_el_catalogo_no_esta_disponible()
    {
        _catalog.GetByBarcodeAsync(Arg.Any<string>())
            .ThrowsAsync(new ExternalCatalogUnavailableException("Proveedor caído"));

        var exception = await Assert.ThrowsAsync<BusinessException>(() =>
            _service.SaveAndAddToPantryAsync(new SaveAndAddProductInputDto { Barcode = NutellaBarcode }));

        exception.Code.ShouldBe(SmartPantryDomainErrorCodes.ExternalCatalogUnavailable);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Debe_rechazar_cantidad_cero_o_negativa_sin_consultar_ni_guardar(int quantity)
    {
        await Assert.ThrowsAsync<AbpValidationException>(() =>
            _service.SaveAndAddToPantryAsync(new SaveAndAddProductInputDto
            {
                Barcode = NutellaBarcode,
                Quantity = quantity
            }));

        await _catalog.DidNotReceive().GetByBarcodeAsync(Arg.Any<string>());
        (await CountProductsAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Debe_rechazar_un_codigo_de_barras_invalido()
    {
        await Assert.ThrowsAsync<AbpValidationException>(() =>
            _service.SaveAndAddToPantryAsync(new SaveAndAddProductInputDto { Barcode = "abc" }));
    }

    [Fact]
    public async Task Debe_agregar_sin_cantidad_ni_vencimiento()
    {
        CatalogReturns(Nutella());

        var item = await _service.SaveAndAddToPantryAsync(new SaveAndAddProductInputDto { Barcode = NutellaBarcode });

        item.Quantity.ShouldBeNull();
        item.Unit.ShouldBeNull();
        item.ExpirationDate.ShouldBeNull();
    }
}