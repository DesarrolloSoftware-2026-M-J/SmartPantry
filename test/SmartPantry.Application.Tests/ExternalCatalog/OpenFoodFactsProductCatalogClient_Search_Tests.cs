using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using SmartPantry.ProductLookup;
using Xunit;

namespace SmartPantry.ExternalCatalog;

public class OpenFoodFactsProductCatalogClient_Search_Tests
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
    public async Task Debe_consultar_Search_a_licious_con_el_texto_la_pagina_y_solo_los_campos_necesarios()
    {
        var (client, handler) = CreateClient(_ => Json("""{"count":0,"hits":[]}"""));

        await client.SearchAsync("arroz", 0, 10);

        var request = handler.LastRequest!;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("search.openfoodfacts.org", request.RequestUri!.Host);
        Assert.Equal("/search", request.RequestUri.AbsolutePath);

        var query = Uri.UnescapeDataString(request.RequestUri.Query);
        Assert.Contains("q=arroz&", query);
        Assert.Contains("page=1&", query);
        Assert.Contains("page_size=10&", query);
        Assert.Contains("fields=code,product_name,brands,image_front_url", query);
    }

    [Fact]
    public async Task Debe_convertir_skipCount_y_maxResultCount_en_numero_de_pagina()
    {
        var (client, handler) = CreateClient(_ => Json("""{"count":0,"hits":[]}"""));

        await client.SearchAsync("arroz", 20, 10);

        var query = Uri.UnescapeDataString(handler.LastRequest!.RequestUri!.Query);
        Assert.Contains("page=3&", query);
        Assert.Contains("page_size=10&", query);
    }

    [Fact]
    public async Task Debe_usar_la_URL_base_de_busqueda_configurada()
    {
        var handler = new StubHttpMessageHandler(_ => Json("""{"count":0,"hits":[]}"""));
        var client = new OpenFoodFactsProductCatalogClient(
            new HttpClient(handler),
            Options.Create(new OpenFoodFactsOptions { SearchBaseUrl = "https://search.example.test/" }));

        await client.SearchAsync("arroz", 0, 10);

        Assert.Equal("search.example.test", handler.LastRequest!.RequestUri!.Host);
    }

    [Fact]
    public async Task Debe_quitar_los_signos_que_rompen_la_sintaxis_de_la_consulta()
    {
        var (client, handler) = CreateClient(_ => Json("""{"count":0,"hits":[]}"""));

        await client.SearchAsync("arroz: \"integral\" (x)", 0, 10);

        var query = Uri.UnescapeDataString(handler.LastRequest!.RequestUri!.Query);
        Assert.Contains("q=arroz integral x&", query);
    }

    [Fact]
    public async Task No_debe_llamar_al_proveedor_si_el_texto_queda_vacio_al_limpiarlo()
    {
        var (client, handler) = CreateClient(_ => Json("""{"count":0,"hits":[]}"""));

        var result = await client.SearchAsync("?? ::", 0, 10);

        Assert.Null(handler.LastRequest);
        Assert.Equal(0, result.TotalCount);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Debe_mapear_el_total_y_los_resultados()
    {
        var (client, _) = CreateClient(_ => Json("""
            {
              "count": 2,
              "page": 1,
              "page_size": 10,
              "hits": [
                {
                  "code": "7790001",
                  "product_name": "Arroz largo fino",
                  "brands": "Gallo",
                  "image_front_url": "https://example.com/a.jpg"
                },
                { "code": "7790002", "product_name": "Arroz integral" }
              ]
            }
            """));

        var result = await client.SearchAsync("arroz", 0, 10);

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);

        Assert.Equal("7790001", result.Items[0].Barcode);
        Assert.Equal("Arroz largo fino", result.Items[0].Name);
        Assert.Equal("Gallo", result.Items[0].Brand);
        Assert.Equal("https://example.com/a.jpg", result.Items[0].ImageUrl);

        Assert.Equal("7790002", result.Items[1].Barcode);
        Assert.Equal("Arroz integral", result.Items[1].Name);
        Assert.Null(result.Items[1].Brand);
        Assert.Null(result.Items[1].ImageUrl);
    }

    [Fact]
    public async Task Debe_aceptar_nombre_por_idioma_y_marcas_como_lista()
    {
        var (client, _) = CreateClient(_ => Json("""
            {
              "count": 1,
              "hits": [
                {
                  "code": "1234567890123",
                  "product_name": { "main": "Rice", "es": "Arroz" },
                  "brands": ["Gallo", "Marca"]
                }
              ]
            }
            """));

        var result = await client.SearchAsync("arroz", 0, 10);

        Assert.Single(result.Items);
        Assert.Equal("Arroz", result.Items[0].Name);
        Assert.Equal("Gallo, Marca", result.Items[0].Brand);
    }

    [Fact]
    public async Task Debe_omitir_los_resultados_sin_codigo_de_barras()
    {
        var (client, _) = CreateClient(_ => Json("""
            {
              "count": 3,
              "hits": [
                { "product_name": "Sin código" },
                { "code": "  ", "product_name": "Código vacío" },
                { "code": "111", "product_name": "Con código" }
              ]
            }
            """));

        var result = await client.SearchAsync("arroz", 0, 10);

        Assert.Single(result.Items);
        Assert.Equal("111", result.Items[0].Barcode);
    }

    [Fact]
    public async Task Debe_tratar_los_textos_vacios_como_datos_ausentes()
    {
        var (client, _) = CreateClient(_ => Json("""
            {
              "count": 1,
              "hits": [ { "code": "111", "product_name": "  ", "brands": "", "image_front_url": " " } ]
            }
            """));

        var result = await client.SearchAsync("arroz", 0, 10);

        Assert.Single(result.Items);
        Assert.Null(result.Items[0].Name);
        Assert.Null(result.Items[0].Brand);
        Assert.Null(result.Items[0].ImageUrl);
    }

    [Fact]
    public async Task Debe_devolver_resultado_vacio_cuando_no_hay_coincidencias()
    {
        var (client, _) = CreateClient(_ => Json("""{"count":0,"hits":[]}"""));

        var result = await client.SearchAsync("zzzzzz", 0, 10);

        Assert.Equal(0, result.TotalCount);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Debe_devolver_resultado_vacio_cuando_la_respuesta_no_trae_hits()
    {
        var (client, _) = CreateClient(_ => Json("""{"count":0}"""));

        var result = await client.SearchAsync("arroz", 0, 10);

        Assert.Equal(0, result.TotalCount);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Debe_devolver_resultado_vacio_cuando_el_proveedor_responde_404()
    {
        var (client, _) = CreateClient(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

        var result = await client.SearchAsync("arroz", 0, 10);

        Assert.Equal(0, result.TotalCount);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Debe_lanzar_RateLimit_cuando_el_proveedor_responde_429()
    {
        var (client, _) = CreateClient(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests));

        await Assert.ThrowsAsync<ExternalCatalogRateLimitException>(
            () => client.SearchAsync("arroz", 0, 10));
    }

    [Fact]
    public async Task Debe_lanzar_Unavailable_cuando_el_proveedor_responde_un_error_del_servidor()
    {
        var (client, _) = CreateClient(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        await Assert.ThrowsAsync<ExternalCatalogUnavailableException>(
            () => client.SearchAsync("arroz", 0, 10));
    }

    [Fact]
    public async Task Debe_lanzar_Unavailable_cuando_falla_la_conexion()
    {
        var (client, _) = CreateClient(_ => throw new HttpRequestException("sin conexión"));

        await Assert.ThrowsAsync<ExternalCatalogUnavailableException>(
            () => client.SearchAsync("arroz", 0, 10));
    }

    [Fact]
    public async Task Debe_lanzar_Unavailable_cuando_se_agota_el_tiempo_de_espera()
    {
        var (client, _) = CreateClient(_ => throw new TaskCanceledException("timeout"));

        await Assert.ThrowsAsync<ExternalCatalogUnavailableException>(
            () => client.SearchAsync("arroz", 0, 10));
    }

    [Fact]
    public async Task Debe_lanzar_Unavailable_cuando_la_respuesta_no_es_un_JSON_valido()
    {
        var (client, _) = CreateClient(_ => Json("esto no es json"));

        await Assert.ThrowsAsync<ExternalCatalogUnavailableException>(
            () => client.SearchAsync("arroz", 0, 10));
    }
}