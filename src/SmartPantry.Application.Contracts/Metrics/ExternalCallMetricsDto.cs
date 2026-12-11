namespace SmartPantry.Metrics;

public class ExternalCallMetricsDto
{
    public long TotalCalls { get; set; }

    public long ErrorCalls { get; set; }

    /// <summary>Duración promedio en ms. Nulo si no hay llamadas (no se inventa un 0).</summary>
    public double? AverageDurationMs { get; set; }
}