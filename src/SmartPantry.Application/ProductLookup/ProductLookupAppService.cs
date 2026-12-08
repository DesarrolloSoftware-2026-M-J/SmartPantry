using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.PreferenceAlerts;

namespace SmartPantry.ProductLookup;

[Authorize]
public class ProductLookupAppService : SmartPantryAppService, IProductLookupAppService
{
    private readonly IExternalProductCatalogClient _catalogClient;
    private readonly IPreferenceAlertCalculator _alertCalculator;

    public ProductLookupAppService(
        IExternalProductCatalogClient catalogClient,
        IPreferenceAlertCalculator alertCalculator)
    {
        _catalogClient = catalogClient;
        _alertCalculator = alertCalculator;
    }

    public async Task<ProductLookupResultDto> GetByBarcodeAsync(BarcodeLookupInputDto input)
    {
        try
        {
            var external = await _catalogClient.GetByBarcodeAsync(input.Barcode);

            if (external is null)
            {
                return new ProductLookupResultDto
                {
                    Status = ProductLookupStatus.NotFound,
                    Barcode = input.Barcode
                };
            }

            var alertContext = await _alertCalculator.GetContextAsync();

            return new ProductLookupResultDto
            {
                Status = ProductLookupStatus.Found,
                Barcode = external.Barcode,
                Name = external.Name,
                Brand = external.Brand,
                ImageUrl = external.ImageUrl,
                Categories = external.Categories,
                Ingredients = external.Ingredients,
                Allergens = external.Allergens,
                NutriScore = external.NutriScore,
                Nova = external.Nova,
                Source = external.Source,
                PreferenceAlert = _alertCalculator.Calculate(
                    alertContext, external.Allergens, external.Ingredients),
                HouseholdAlerts = _alertCalculator.CalculateHousehold(
                    alertContext, external.Allergens, external.Ingredients).ToList()
            };
        }
        catch (ExternalCatalogRateLimitException)
        {
            return new ProductLookupResultDto
            {
                Status = ProductLookupStatus.RateLimited,
                Barcode = input.Barcode
            };
        }
        catch (ExternalCatalogUnavailableException)
        {
            return new ProductLookupResultDto
            {
                Status = ProductLookupStatus.ServiceUnavailable,
                Barcode = input.Barcode
            };
        }
    }

    public async Task<ProductSearchResultDto> GetByTextAsync(ProductSearchInputDto input)
    {
        var skipCount = Math.Max(input.SkipCount, 0);
        var maxResultCount = Math.Clamp(input.MaxResultCount, 1, ProductSearchConsts.MaxPageSize);

        try
        {
            var result = await _catalogClient.SearchAsync(input.Text.Trim(), skipCount, maxResultCount);

            if (result.TotalCount == 0)
            {
                return new ProductSearchResultDto { Status = ProductLookupStatus.NotFound };
            }

            return new ProductSearchResultDto
            {
                Status = ProductLookupStatus.Found,
                TotalCount = result.TotalCount,
                Items = result.Items
                    .Select(item => new ProductSearchItemDto
                    {
                        Barcode = item.Barcode,
                        Name = item.Name,
                        Brand = item.Brand,
                        ImageUrl = item.ImageUrl
                    })
                    .ToList()
            };
        }
        catch (ExternalCatalogRateLimitException)
        {
            return new ProductSearchResultDto { Status = ProductLookupStatus.RateLimited };
        }
        catch (ExternalCatalogUnavailableException)
        {
            return new ProductSearchResultDto { Status = ProductLookupStatus.ServiceUnavailable };
        }
    }
}