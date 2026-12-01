using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;   
using Microsoft.Extensions.Options;
using SmartPantry.ProductLookup;

namespace SmartPantry.ExternalCatalog;

public class OpenFoodFactsProductCatalogClient : IExternalProductCatalogClient
{
    private const string Fields =
      "code,product_name,product_name_es,brands,image_front_url," + "categories_tags,ingredients_tags,allergens_tags,nutriscore_grade,nova_group";
    private const string SearchFields = "code,product_name,brands,image_front_url";
    private const string SearchLanguages = "es,en";
    private readonly HttpClient _http;
    private readonly OpenFoodFactsOptions _options;
    public OpenFoodFactsProductCatalogClient(HttpClient http)
        : this(http, new OpenFoodFactsOptions())
    {
    }

    [ActivatorUtilitiesConstructor]
    public OpenFoodFactsProductCatalogClient(HttpClient http, IOptions<OpenFoodFactsOptions> options)
        : this(http, options.Value)
    {
    }

    private OpenFoodFactsProductCatalogClient(HttpClient http, OpenFoodFactsOptions options)
    {
        _http = http;
        _options = options;
    }

    public async Task<ExternalProductDto?> GetByBarcodeAsync(string barcode)
    {
        var path = $"api/v3/product/{Uri.EscapeDataString(barcode)}?fields={Uri.EscapeDataString(Fields)}";

        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync(path);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ExternalCatalogUnavailableException("No se pudo contactar a Open Food Facts.", ex);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new ExternalCatalogRateLimitException();
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new ExternalCatalogUnavailableException(
                    $"Open Food Facts respondió HTTP {(int)response.StatusCode}.");
            }

            OffProductResponse? body;
            try
            {
                body = await response.Content.ReadFromJsonAsync<OffProductResponse>();
            }
            catch (JsonException ex)
            {
                throw new ExternalCatalogUnavailableException(
                    "Open Food Facts devolvió una respuesta que no pudo interpretarse.", ex);
            }

            if (body?.Product is null)
            {
                return null;
            }

            return new ExternalProductDto
            {
                Barcode = body.Code ?? barcode,
                Name = FirstNonBlank(body.Product.ProductNameEs, body.Product.ProductName),
                Brand = FirstNonBlank(body.Product.Brands),
                ImageUrl = FirstNonBlank(body.Product.ImageFrontUrl),
                Categories = CleanTags(body.Product.CategoriesTags),
                Ingredients = CleanTags(body.Product.IngredientsTags),
                Allergens = CleanTags(body.Product.AllergensTags),
                NutriScore = NormalizeNutriScore(body.Product.NutriscoreGrade),
                Nova = NormalizeNova(body.Product.NovaGroup),
                Source = ProductSources.OpenFoodFacts
            };
        }
    }
    public async Task<ExternalProductSearchResult> SearchAsync(string text, int skipCount, int maxResultCount)
    {
        var query = SanitizeSearchText(text);
        if (query.Length == 0)
        {
            return new ExternalProductSearchResult();
        }

        var pageSize = Math.Max(maxResultCount, 1);
        var page = Math.Max(skipCount, 0) / pageSize + 1;

        var relativePath =
            $"search?q={Uri.EscapeDataString(query)}&page={page}&page_size={pageSize}" +
            $"&langs={Uri.EscapeDataString(SearchLanguages)}&fields={Uri.EscapeDataString(SearchFields)}";
        var url = new Uri(new Uri(_options.SearchBaseUrl), relativePath);

        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync(url);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ExternalCatalogUnavailableException("No se pudo contactar a Open Food Facts.", ex);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ExternalProductSearchResult();
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new ExternalCatalogRateLimitException();
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new ExternalCatalogUnavailableException(
                    $"Open Food Facts respondió HTTP {(int)response.StatusCode}.");
            }

            OffSearchResponse? body;
            try
            {
                body = await response.Content.ReadFromJsonAsync<OffSearchResponse>();
            }
            catch (JsonException ex)
            {
                throw new ExternalCatalogUnavailableException(
                    "Open Food Facts devolvió una respuesta que no pudo interpretarse.", ex);
            }

            var items = (body?.Hits ?? new List<OffSearchHit>())
                .Where(hit => !string.IsNullOrWhiteSpace(hit.Code))
                .Select(hit => new ExternalProductDto
                {
                    Barcode = hit.Code!.Trim(),
                    Name = FirstNonBlank(hit.ProductName),
                    Brand = FirstNonBlank(hit.Brands),
                    ImageUrl = FirstNonBlank(hit.ImageFrontUrl)
                })
                .ToList();

            return new ExternalProductSearchResult
            {
                TotalCount = body?.Count ?? 0,
                Items = items
            };
        }
    }

    private static string SanitizeSearchText(string? text)
    {
        var cleaned = new string((text ?? string.Empty)
            .Select(c => char.IsLetterOrDigit(c) ? c : ' ')
            .ToArray());

        return string.Join(' ', cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
    
    private static List<string> CleanTags(IEnumerable<string>? tags) =>
        (tags ?? Enumerable.Empty<string>())
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.Trim())
            .Select(tag => tag.Contains(':') ? tag[(tag.IndexOf(':') + 1)..] : tag)
            .Where(tag => tag.Length > 0)
            .Distinct()
            .ToList();

    private static string? NormalizeNutriScore(string? grade)
    {
        var value = grade?.Trim().ToUpperInvariant();
        return value is "A" or "B" or "C" or "D" or "E" ? value : null;
    }

    private static int? NormalizeNova(int? group) =>
        group is >= 1 and <= 4 ? group : null;

    private static string? FirstNonBlank(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
}