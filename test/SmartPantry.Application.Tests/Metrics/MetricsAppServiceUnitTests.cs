using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SmartPantry.ExternalCalls;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Xunit;

namespace SmartPantry.Metrics;

public class MetricsAppServiceUnitTests
{
    private readonly List<ExternalCallLog> _logs = new();
    private readonly MetricsAppService _service;

    public MetricsAppServiceUnitTests()
    {
        var repo = Substitute.For<IRepository<ExternalCallLog, Guid>>();
        repo.GetQueryableAsync().Returns(_ => Task.FromResult(_logs.AsQueryable()));

        var services = new ServiceCollection();
        services.AddSingleton<IAsyncQueryableExecuter>(
            new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));

        _service = new MetricsAppService(repo)
        {
            LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
        };
    }

    private void Add(ExternalCallType type, int ms, ExternalCallResult result) =>
        _logs.Add(new ExternalCallLog(Guid.NewGuid(), type, ms, result));

    [Fact]
    public async Task Without_Logs_Should_Return_Zeros_And_Null_Average()
    {
        var m = await _service.GetIntegrationMetricsAsync();

        m.TotalCalls.ShouldBe(0);
        m.ErrorCalls.ShouldBe(0);
        m.AverageDurationMs.ShouldBeNull();
        m.ByType.Count.ShouldBe(2);
        m.ByType.ShouldAllBe(x => x.TotalCalls == 0 && x.AverageDurationMs == null);
    }

    [Fact]
    public async Task Should_Compute_Totals_Errors_And_Average()
    {
        Add(ExternalCallType.Barcode, 100, ExternalCallResult.Success);
        Add(ExternalCallType.Barcode, 300, ExternalCallResult.Error);
        Add(ExternalCallType.Text, 200, ExternalCallResult.Success);

        var m = await _service.GetIntegrationMetricsAsync();

        m.TotalCalls.ShouldBe(3);
        m.ErrorCalls.ShouldBe(1);
        m.AverageDurationMs.ShouldBe(200d);
    }

    [Fact]
    public async Task Should_Break_Down_By_Type()
    {
        Add(ExternalCallType.Barcode, 100, ExternalCallResult.Success);
        Add(ExternalCallType.Barcode, 300, ExternalCallResult.Error);
        Add(ExternalCallType.Text, 50, ExternalCallResult.Success);

        var m = await _service.GetIntegrationMetricsAsync();

        var barcode = m.ByType.Single(x => x.CallType == ExternalCallType.Barcode);
        barcode.TotalCalls.ShouldBe(2);
        barcode.ErrorCalls.ShouldBe(1);
        barcode.AverageDurationMs.ShouldBe(200d);

        var text = m.ByType.Single(x => x.CallType == ExternalCallType.Text);
        text.TotalCalls.ShouldBe(1);
        text.ErrorCalls.ShouldBe(0);
        text.AverageDurationMs.ShouldBe(50d);
    }

    [Fact]
    public async Task A_Type_Without_Calls_Should_Appear_With_Zeros()
    {
        Add(ExternalCallType.Barcode, 100, ExternalCallResult.Success);

        var m = await _service.GetIntegrationMetricsAsync();

        var text = m.ByType.Single(x => x.CallType == ExternalCallType.Text);
        text.TotalCalls.ShouldBe(0);
        text.AverageDurationMs.ShouldBeNull();
    }
}