using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.PantryItems;
using SmartPantry.ProductLookup;
using SmartPantry.Products;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace SmartPantry.ProductSave;

[Authorize]
public class ProductSaveAppService : SmartPantryAppService, IProductSaveAppService
{
    private readonly IRepository<Product, Guid> _productRepository;
    private readonly IExternalProductCatalogClient _catalogClient;
    private readonly IPantryItemAppService _pantryItemAppService;

    public ProductSaveAppService(
        IRepository<Product, Guid> productRepository,
        IExternalProductCatalogClient catalogClient,
        IPantryItemAppService pantryItemAppService)
    {
        _productRepository = productRepository;
        _catalogClient = catalogClient;
        _pantryItemAppService = pantryItemAppService;
    }

    public async Task<PantryItemDto> SaveAndAddToPantryAsync(SaveAndAddProductInputDto input)
    {
        var barcode = input.Barcode.Trim();

        var product = await _productRepository.FindAsync(x => x.Barcode == barcode)
                      ?? await CreateFromCatalogAsync(barcode);

        return await _pantryItemAppService.CreateAsync(new CreatePantryItemDto
        {
            ProductId = product.Id,
            Quantity = input.Quantity,
            Unit = input.Unit,
            ExpirationDate = input.ExpirationDate
        });
    }

    private async Task<Product> CreateFromCatalogAsync(string barcode)
    {
        ExternalProductDto? external;

        try
        {
            external = await _catalogClient.GetByBarcodeAsync(barcode);
        }
        catch (ExternalCatalogRateLimitException)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.ExternalCatalogRateLimited);
        }
        catch (ExternalCatalogUnavailableException)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.ExternalCatalogUnavailable);
        }

        if (external is null)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.ProductNotFoundInCatalog);
        }

        if (string.IsNullOrWhiteSpace(external.Name))
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.ProductNameRequired);
        }

        var product = new Product(
            GuidGenerator.Create(),
            Truncate(external.Name, ProductConsts.MaxNameLength)!,
            Truncate(external.Brand, ProductConsts.MaxBrandLength),
            barcode,
            external.Ingredients,
            external.Allergens);

        await _productRepository.InsertAsync(product, autoSave: true);
        return product;
    }

    private static string? Truncate(string? value, int maxLength)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        return text.Length <= maxLength ? text : text[..maxLength];
    }
}