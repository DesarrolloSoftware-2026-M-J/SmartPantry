using System;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.ExternalCalls;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Modularity;
using Xunit;

namespace SmartPantry.Metrics;

public abstract class MetricsAppServiceTests<TModule> : SmartPantryApplicationTestBase<TModule>
    where TModule : IAbpModule
{
    private readonly IMetricsAppService _metricsAppService;
    private readonly IRepository<ExternalCallLog, Guid> _repository;

    protected MetricsAppServiceTests()
    {
        _metricsAppService = GetRequiredService<IMetricsAppService>();
        _repository = GetRequiredService<IRepository<ExternalCallLog, Guid>>();
    }

    private async Task AddLogAsync(ExternalCallType type, int durationMs, ExternalCallResult result)
    {
        await WithUnitOfWorkAsync(async () =>
        {
            await _repository.InsertAsync(
                new ExternalCallLog(Guid.NewGuid(), type, durationMs, result),
                autoSave: true);
        });
    }

    [Fact]
    public async Task Sin_registros_devuelve_ceros_y_promedio_nulo()
    {
        var metrics = await _metricsAppService.GetIntegrationMetricsAsync();

        metrics.TotalCalls.ShouldBe(0);
        metrics.ErrorCalls.ShouldBe(0);
        metrics.AverageDurationMs.ShouldBeNull();
        metrics.ByType.Count.ShouldBe(2);
        metrics.ByType.ShouldAllBe(x => x.TotalCalls == 0 && x.AverageDurationMs == null);
    }

    [Fact]
    public async Task Calcula_total_errores_y_promedio()
    {
        await AddLogAsync(ExternalCallType.Barcode, 100, ExternalCallResult.Success);
        await AddLogAsync(ExternalCallType.Barcode, 300, ExternalCallResult.Error);
        await AddLogAsync(ExternalCallType.Text, 200, ExternalCallResult.Success);

        var metrics = await _metricsAppService.GetIntegrationMetricsAsync();

        metrics.TotalCalls.ShouldBe(3);
        metrics.ErrorCalls.ShouldBe(1);
        metrics.AverageDurationMs.ShouldBe(200d);
    }

    [Fact]
    public async Task Desglosa_por_tipo()
    {
        await AddLogAsync(ExternalCallType.Barcode, 100, ExternalCallResult.Success);
        await AddLogAsync(ExternalCallType.Barcode, 300, ExternalCallResult.Error);
        await AddLogAsync(ExternalCallType.Text, 600, ExternalCallResult.Success);

        var metrics = await _metricsAppService.GetIntegrationMetricsAsync();

        var barcode = metrics.ByType.Find(x => x.CallType == ExternalCallType.Barcode)!;
        barcode.TotalCalls.ShouldBe(2);
        barcode.ErrorCalls.ShouldBe(1);
        barcode.AverageDurationMs.ShouldBe(200d);

        var text = metrics.ByType.Find(x => x.CallType == ExternalCallType.Text)!;
        text.TotalCalls.ShouldBe(1);
        text.ErrorCalls.ShouldBe(0);
        text.AverageDurationMs.ShouldBe(600d);
    }

    [Fact]
    public async Task Un_tipo_sin_llamadas_aparece_igual_con_ceros()
    {
        await AddLogAsync(ExternalCallType.Barcode, 150, ExternalCallResult.Success);

        var metrics = await _metricsAppService.GetIntegrationMetricsAsync();

        metrics.ByType.Count.ShouldBe(2);
        var text = metrics.ByType.Find(x => x.CallType == ExternalCallType.Text)!;
        text.TotalCalls.ShouldBe(0);
        text.ErrorCalls.ShouldBe(0);
        text.AverageDurationMs.ShouldBeNull();
    }

    [Fact]
    public void El_servicio_exige_el_permiso_ViewMetrics()
    {
        var attribute = (Microsoft.AspNetCore.Authorization.AuthorizeAttribute?)Attribute.GetCustomAttribute(
            typeof(MetricsAppService),
            typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute));

        attribute.ShouldNotBeNull();
        attribute!.Policy.ShouldBe(SmartPantry.Permissions.SmartPantryPermissions.ViewMetrics);
    }
}
