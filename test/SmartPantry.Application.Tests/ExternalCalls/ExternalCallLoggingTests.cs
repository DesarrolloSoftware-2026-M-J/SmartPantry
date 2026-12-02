using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using SmartPantry.ExternalCatalog;
using SmartPantry.ProductLookup;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Modularity;
using Xunit;

namespace SmartPantry.ExternalCalls;

public abstract class ExternalCallLoggingTests<TModule> : SmartPantryApplicationTestBase<TModule>
    where TModule : IAbpModule
{
    private readonly IExternalCallRecorder _recorder;
    private readonly IRepository<ExternalCallLog, Guid> _logs;

    protected ExternalCallLoggingTests()
    {
        _recorder = GetRequiredService<IExternalCallRecorder>();
        _logs = GetRequiredService<IRepository<ExternalCallLog, Guid>>();
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpResponseMessage> _responder;

        public StubHttpMessageHandler(Func<HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_responder());
        }
    }

    private IExternalProductCatalogClient CreateClient(Func<HttpResponseMessage> responder)
    {
        var http = new HttpClient(new StubHttpMessageHandler(responder))
        {
            BaseAddress = new Uri("https://world.openfoodfacts.org/")
        };

        return new LoggingProductCatalogClient(
            new OpenFoodFactsProductCatalogClient(http),
            _recorder,
            NullLogger<LoggingProductCatalogClient>.Instance);
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private Task<ExternalCallLog[]> GetLogsAsync() =>
        WithUnitOfWorkAsync(async () => (await _logs.GetListAsync()).ToArray());

    [Fact]
    public async Task Debe_guardar_tipo_duracion_resultado_y_fecha()
    {
        await _recorder.RecordAsync(ExternalCallType.Text, 120, ExternalCallResult.Success);

        var logs = await GetLogsAsync();

        var log = logs.ShouldHaveSingleItem();
        log.CallType.ShouldBe(ExternalCallType.Text);
        log.DurationMs.ShouldBe(120);
        log.Result.ShouldBe(ExternalCallResult.Success);
        log.CreationTime.ShouldBeGreaterThan(DateTime.UtcNow.AddDays(-1));
        log.CreationTime.ShouldBeLessThan(DateTime.UtcNow.AddDays(1));
    }

    [Fact]
    public async Task Debe_registrar_una_llamada_exitosa_por_codigo_de_barras()
    {
        var client = CreateClient(() => Json("""{"code":"1","product":{"product_name":"Arroz"}}"""));

        var product = await client.GetByBarcodeAsync("7790000000017");

        product.ShouldNotBeNull();
        var log = (await GetLogsAsync()).ShouldHaveSingleItem();
        log.CallType.ShouldBe(ExternalCallType.Barcode);
        log.Result.ShouldBe(ExternalCallResult.Success);
    }

    [Fact]
    public async Task Debe_registrar_como_exito_un_producto_inexistente()
    {
        var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.NotFound));

        var product = await client.GetByBarcodeAsync("0000000000000");

        product.ShouldBeNull();
        var log = (await GetLogsAsync()).ShouldHaveSingleItem();
        log.Result.ShouldBe(ExternalCallResult.Success);
    }

    [Fact]
    public async Task Debe_registrar_un_error_cuando_el_catalogo_falla()
    {
        var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        await Assert.ThrowsAsync<ExternalCatalogUnavailableException>(() => client.GetByBarcodeAsync("7790000000017"));

        var log = (await GetLogsAsync()).ShouldHaveSingleItem();
        log.CallType.ShouldBe(ExternalCallType.Barcode);
        log.Result.ShouldBe(ExternalCallResult.Error);
    }

    [Fact]
    public async Task Debe_registrar_un_error_cuando_hay_limite_de_uso()
    {
        var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.TooManyRequests));

        await Assert.ThrowsAsync<ExternalCatalogRateLimitException>(() => client.GetByBarcodeAsync("7790000000017"));

        var log = (await GetLogsAsync()).ShouldHaveSingleItem();
        log.Result.ShouldBe(ExternalCallResult.Error);
    }

    [Fact]
    public void No_debe_guardar_la_respuesta_ni_datos_de_la_consulta()
    {
        var properties = typeof(ExternalCallLog)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Select(property => property.Name)
            .OrderBy(name => name)
            .ToArray();

        properties.ShouldBe(new[] { "CallType", "CreationTime", "DurationMs", "Result" });
    }
}