using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SmartPantry.ExternalCalls;
using SmartPantry.ProductLookup;
using Xunit;

namespace SmartPantry.ExternalCatalog;

public class LoggingProductCatalogClient_Tests
{
    private readonly IExternalProductCatalogClient _inner;
    private readonly IExternalCallRecorder _recorder;
    private readonly LoggingProductCatalogClient _client;

    public LoggingProductCatalogClient_Tests()
    {
        _inner = Substitute.For<IExternalProductCatalogClient>();
        _recorder = Substitute.For<IExternalCallRecorder>();
        _client = new LoggingProductCatalogClient(
            _inner,
            _recorder,
            NullLogger<LoggingProductCatalogClient>.Instance);
    }

    [Fact]
    public async Task Debe_registrar_exito_en_la_busqueda_por_codigo()
    {
        var product = new ExternalProductDto { Barcode = "3017620422003", Name = "Nutella" };
        _inner.GetByBarcodeAsync("3017620422003").Returns(Task.FromResult<ExternalProductDto?>(product));

        var result = await _client.GetByBarcodeAsync("3017620422003");

        Assert.Same(product, result);
        await _recorder.Received(1).RecordAsync(
            ExternalCallType.Barcode, Arg.Any<int>(), ExternalCallResult.Success);
    }

    [Fact]
    public async Task Debe_registrar_exito_en_la_busqueda_por_texto()
    {
        var searchResult = new ExternalProductSearchResult();
        _inner.SearchAsync("arroz", 0, 10).Returns(Task.FromResult(searchResult));

        var result = await _client.SearchAsync("arroz", 0, 10);

        Assert.Same(searchResult, result);
        await _recorder.Received(1).RecordAsync(
            ExternalCallType.Text, Arg.Any<int>(), ExternalCallResult.Success);
    }

    [Fact]
    public async Task Debe_registrar_como_exito_un_producto_inexistente()
    {
        _inner.GetByBarcodeAsync(Arg.Any<string>()).Returns(Task.FromResult<ExternalProductDto?>(null));

        var result = await _client.GetByBarcodeAsync("0000000000000");

        Assert.Null(result);
        await _recorder.Received(1).RecordAsync(
            ExternalCallType.Barcode, Arg.Any<int>(), ExternalCallResult.Success);
    }

    [Fact]
    public async Task Debe_registrar_error_y_relanzar_cuando_el_servicio_no_esta_disponible()
    {
        _inner.GetByBarcodeAsync(Arg.Any<string>())
            .ThrowsAsync(new ExternalCatalogUnavailableException("Proveedor caído"));

        await Assert.ThrowsAsync<ExternalCatalogUnavailableException>(() => _client.GetByBarcodeAsync("3017620422003"));

        await _recorder.Received(1).RecordAsync(
            ExternalCallType.Barcode, Arg.Any<int>(), ExternalCallResult.Error);
    }

    [Fact]
    public async Task Debe_registrar_error_y_relanzar_cuando_hay_limite_de_uso()
    {
        _inner.SearchAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>())
            .ThrowsAsync(new ExternalCatalogRateLimitException());

        await Assert.ThrowsAsync<ExternalCatalogRateLimitException>(() => _client.SearchAsync("arroz", 0, 10));

        await _recorder.Received(1).RecordAsync(
            ExternalCallType.Text, Arg.Any<int>(), ExternalCallResult.Error);
    }

    [Fact]
    public async Task Debe_medir_la_duracion_de_la_llamada()
    {
        _inner.GetByBarcodeAsync(Arg.Any<string>()).Returns(async _ =>
        {
            await Task.Delay(60);
            return (ExternalProductDto?)null;
        });

        await _client.GetByBarcodeAsync("3017620422003");

        await _recorder.Received(1).RecordAsync(
            ExternalCallType.Barcode, Arg.Is<int>(ms => ms >= 40), ExternalCallResult.Success);
    }

    [Fact]
    public async Task Un_fallo_al_registrar_no_debe_romper_la_busqueda()
    {
        var product = new ExternalProductDto { Barcode = "3017620422003", Name = "Nutella" };
        _inner.GetByBarcodeAsync(Arg.Any<string>()).Returns(Task.FromResult<ExternalProductDto?>(product));
        _recorder.RecordAsync(Arg.Any<ExternalCallType>(), Arg.Any<int>(), Arg.Any<ExternalCallResult>())
            .ThrowsAsync(new InvalidOperationException("base caída"));

        var result = await _client.GetByBarcodeAsync("3017620422003");

        Assert.Same(product, result);
    }

    [Fact]
    public async Task Un_fallo_al_registrar_no_debe_ocultar_el_error_original()
    {
        _inner.GetByBarcodeAsync(Arg.Any<string>())
            .ThrowsAsync(new ExternalCatalogUnavailableException("Proveedor caído"));
        _recorder.RecordAsync(Arg.Any<ExternalCallType>(), Arg.Any<int>(), Arg.Any<ExternalCallResult>())
            .ThrowsAsync(new InvalidOperationException("base caída"));

        await Assert.ThrowsAsync<ExternalCatalogUnavailableException>(() => _client.GetByBarcodeAsync("3017620422003"));
    }
}