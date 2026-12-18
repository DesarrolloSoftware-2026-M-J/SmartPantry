using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SmartPantry.Metrics;

public interface IMetricsAppService : IApplicationService
{
    Task<IntegrationMetricsDto> GetIntegrationMetricsAsync();
}
