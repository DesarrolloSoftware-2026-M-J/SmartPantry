using System.Collections.Generic;
using SmartPantry.ExternalCalls;

namespace SmartPantry.Metrics;

public class IntegrationMetricsDto : ExternalCallMetricsDto
{
    public List<ExternalCallTypeMetricsDto> ByType { get; set; } = new();
}

public class ExternalCallTypeMetricsDto : ExternalCallMetricsDto
{
    public ExternalCallType CallType { get; set; }
}