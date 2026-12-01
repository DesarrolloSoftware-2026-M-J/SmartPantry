using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SmartPantry.ProductLookup;
using Xunit;

namespace SmartPantry.ExternalCatalog;

public class OpenFoodFactsProductCatalogClient_Detail_Tests
{
    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public HttpRequestMessage? LastRequest { get; private set; }

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(_responder(request));
        }
    }

    private static (OpenFoodFactsProductCatalogClient Client, StubHttpMessageHandler Handler) CreateClient(
        Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        var handler = new StubHttpMessageHandler(responder);
        var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://world.openfoodfacts.org/")
        };
        return (new OpenFoodFactsProductCatalogClient(http), handler);
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    [Fact]
    public async Task Debe_pedir_los_campos_del_detalle()
    {
        var (client, handler) = CreateClient(_ => Json("""{"code":"1","product":{}}"""));

        await client.GetByBarcodeAsync("1");

        var query = Uri.UnescapeDataString(handler.LastRequest!.RequestUri!.Query);
        Assert.Contains("categories_tags", query);
        Assert.Contains("ingredients_tags", query);
        Assert.Contains("allergens_tags", query);
        Assert.Contains("nutriscore_grade", query);
        Assert.Contains("nova_group", query);
    }

    [Fact]
    public async Task Debe_mapear_el_detalle_completo()
    {
        var (client, _) = CreateClient(_ => Json("""
            {
              "code": "3017620422003",
              "product": {
                "product_name": "Nutella",
                "brands": "Ferrero",
                "image_front_url": "https://example.com/front.jpg",
                "categories_tags": ["en:spreads", "en:chocolate-spreads"],
                "ingredients_tags": ["en:sugar", "en:palm-oil"],
                "allergens_tags": ["en:milk", "en:nuts"],
                "nutriscore_grade": "e",
                "nova_group": 4
              }
            }
            """));

        var result = await client.GetByBarcodeAsync("3017620422003");

        Assert.NotNull(result);
        Assert.Equal(new[] { "spreads", "chocolate-spreads" }, result!.Categories);
        Assert.Equal(new[] { "sugar", "palm-oil" }, result.Ingredients);
        Assert.Equal(new[] { "milk", "nuts" }, result.Allergens);
        Assert.Equal("E", result.NutriScore);
        Assert.Equal(4, result.Nova);
        Assert.Equal(ProductSources.OpenFoodFacts, result.Source);
    }

    [Fact]
    public async Task Debe_dejar_listas_vacias_y_nulos_cuando_los_datos_faltan()
    {
        var (client, _) = CreateClient(_ => Json("""
            {"code":"7790000000017","product":{"product_name":"Arroz"}}
            """));

        var result = await client.GetByBarcodeAsync("7790000000017");

        Assert.NotNull(result);
        Assert.Empty(result!.Categories);
        Assert.Empty(result.Ingredients);
        Assert.Empty(result.Allergens);
        Assert.Null(result.NutriScore);
        Assert.Null(result.Nova);
        Assert.Equal(ProductSources.OpenFoodFacts, result.Source);
    }

    [Fact]
    public async Task Debe_quitar_el_prefijo_de_idioma_los_vacios_y_los_repetidos()
    {
        var (client, _) = CreateClient(_ => Json("""
            {
              "code": "1",
              "product": { "allergens_tags": ["en:milk", "es:leche", "milk", "  ", ""] }
            }
            """));

        var result = await client.GetByBarcodeAsync("1");

        Assert.Equal(new[] { "milk", "leche" }, result!.Allergens);
    }

    [Theory]
    [InlineData("a", "A")]
    [InlineData("e", "E")]
    [InlineData("unknown", null)]
    [InlineData("not-applicable", null)]
    [InlineData("", null)]
    public async Task Debe_aceptar_solo_letras_A_a_E_en_el_Nutri_Score(string grade, string? expected)
    {
        var json = "{\"code\":\"1\",\"product\":{\"nutriscore_grade\":\"" + grade + "\"}}";
        var (client, _) = CreateClient(_ => Json(json));

        var result = await client.GetByBarcodeAsync("1");

        Assert.Equal(expected, result!.NutriScore);
    }

    [Theory]
    [InlineData("4", 4)]
    [InlineData("\"3\"", 3)]
    [InlineData("4.0", 4)]
    [InlineData("7", null)]
    [InlineData("0", null)]
    [InlineData("\"unknown\"", null)]
    [InlineData("null", null)]
    public async Task Debe_aceptar_NOVA_del_1_al_4_aunque_llegue_como_texto_o_decimal(string novaJson, int? expected)
    {
        var json = "{\"code\":\"1\",\"product\":{\"nova_group\":" + novaJson + "}}";
        var (client, _) = CreateClient(_ => Json(json));

        var result = await client.GetByBarcodeAsync("1");

        Assert.Equal(expected, result!.Nova);
    }

    [Fact]
    public async Task Debe_ignorar_los_campos_con_forma_inesperada_sin_romper()
    {
        var (client, _) = CreateClient(_ => Json("""
            {
              "code": "1",
              "product": {
                "allergens_tags": "en:milk",
                "ingredients_tags": { "a": 1 },
                "categories_tags": [1, null, "en:food"]
              }
            }
            """));

        var result = await client.GetByBarcodeAsync("1");

        Assert.NotNull(result);
        Assert.Empty(result!.Allergens);
        Assert.Empty(result.Ingredients);
        Assert.Equal(new[] { "food" }, result.Categories);
    }
}