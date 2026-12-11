using System.Threading.Tasks;

namespace SmartPantry.ProductLookup;

public interface IExternalProductCatalogClient
{
    Task<ExternalProductDto?> GetByBarcodeAsync(string barcode);

    Task<ExternalProductSearchResult> SearchAsync(string text, int skipCount, int maxResultCount);
}
