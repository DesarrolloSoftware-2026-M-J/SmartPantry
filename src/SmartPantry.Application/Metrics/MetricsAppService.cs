using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.ExternalCalls;
using SmartPantry.Permissions;
using Volo.Abp.Domain.Repositories;

namespace SmartPantry.Metrics;

[Authorize(SmartPantryPermissions.ViewMetrics)]
public class MetricsAppService : SmartPantryAppService, IMetricsAppService
{
    private readonly IRepository<ExternalCallLog, Guid> _repository;

    public MetricsAppService(IRepository<ExternalCallLog, Guid> repository)
    {
        _repository = repository;
    }

    public async Task<IntegrationMetricsDto> GetIntegrationMetricsAsync()
    {
        var queryable = await _repository.GetQueryableAsync();

        // Agregación en la base: una sola consulta, sin cargar los registros.
        var groups = await AsyncExecuter.ToListAsync(
            queryable
                .GroupBy(x => new { x.CallType, x.Result })
                .Select(g => new
                {
                    g.Key.CallType,
                    g.Key.Result,
                    Count = g.Count(),
                    DurationSum = g.Sum(x => (long)x.DurationMs)
                }));

        var byType = new List<ExternalCallTypeMetricsDto>();
        foreach (var callType in Enum.GetValues<ExternalCallType>())
        {
            var rows = groups.Where(x => x.CallType == callType).ToList();
            byType.Add(BuildTypeMetrics(callType, rows.Select(r => (r.Result, r.Count, r.DurationSum))));
        }

        var all = groups.Select(r => (r.Result, r.Count, r.DurationSum)).ToList();
        var total = Summarize(all);

        return new IntegrationMetricsDto
        {
            TotalCalls = total.TotalCalls,
            ErrorCalls = total.ErrorCalls,
            AverageDurationMs = total.AverageDurationMs,
            ByType = byType
        };
    }

    private static ExternalCallTypeMetricsDto BuildTypeMetrics(
        ExternalCallType callType,
        IEnumerable<(ExternalCallResult Result, int Count, long DurationSum)> rows)
    {
        var summary = Summarize(rows.ToList());
        return new ExternalCallTypeMetricsDto
        {
            CallType = callType,
            TotalCalls = summary.TotalCalls,
            ErrorCalls = summary.ErrorCalls,
            AverageDurationMs = summary.AverageDurationMs
        };
    }

    private static ExternalCallMetricsDto Summarize(
        List<(ExternalCallResult Result, int Count, long DurationSum)> rows)
    {
        long total = rows.Sum(x => (long)x.Count);
        long errors = rows.Where(x => x.Result == ExternalCallResult.Error).Sum(x => (long)x.Count);
        long durationSum = rows.Sum(x => x.DurationSum);

        return new ExternalCallMetricsDto
        {
            TotalCalls = total,
            ErrorCalls = errors,
            AverageDurationMs = total == 0 ? null : (double)durationSum / total
        };
    }
}