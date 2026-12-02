using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SmartPantry.ExternalCalls;
using SmartPantry.ProductLookup;

namespace SmartPantry.ExternalCatalog;

public class LoggingProductCatalogClient : IExternalProductCatalogClient
{
    private readonly IExternalProductCatalogClient _inner;
    private readonly IExternalCallRecorder _recorder;
    private readonly ILogger<LoggingProductCatalogClient> _logger;

    public LoggingProductCatalogClient(
        IExternalProductCatalogClient inner,
        IExternalCallRecorder recorder,
        ILogger<LoggingProductCatalogClient> logger)
    {
        _inner = inner;
        _recorder = recorder;
        _logger = logger;
    }

    public Task<ExternalProductDto?> GetByBarcodeAsync(string barcode)
    {
        return MeasureAsync(ExternalCallType.Barcode, () => _inner.GetByBarcodeAsync(barcode));
    }

    public Task<ExternalProductSearchResult> SearchAsync(string text, int skipCount, int maxResultCount)
    {
        return MeasureAsync(ExternalCallType.Text, () => _inner.SearchAsync(text, skipCount, maxResultCount));
    }

    private async Task<T> MeasureAsync<T>(ExternalCallType callType, Func<Task<T>> call)
    {
        var stopwatch = Stopwatch.StartNew();
        T result;

        try
        {
            result = await call();
        }
        catch
        {
            await RecordSafelyAsync(callType, stopwatch, ExternalCallResult.Error);
            throw;
        }

        await RecordSafelyAsync(callType, stopwatch, ExternalCallResult.Success);
        return result;
    }

    private async Task RecordSafelyAsync(ExternalCallType callType, Stopwatch stopwatch, ExternalCallResult result)
    {
        stopwatch.Stop();
        var durationMs = (int)Math.Min(stopwatch.ElapsedMilliseconds, int.MaxValue);

        try
        {
            await _recorder.RecordAsync(callType, durationMs, result);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo registrar la llamada externa.");
        }
    }
}