namespace PindahLatencyTest.Models;

public record RequestResult(bool IsSuccess, double DurationMs, string? ErrorMessage = null);

public class BenchmarkResult
{
    public string Endpoint { get; set; } = string.Empty;
    public int TotalRequests { get; set; }
    public int SuccessfulRequests { get; set; }
    public int FailedRequests { get; set; }
    
    public double AverageLatencyMs { get; set; }
    public double MinLatencyMs { get; set; }
    public double MaxLatencyMs { get; set; }
    public double MedianLatencyMs { get; set; }
    public double StdDevMs { get; set; }
    public double P95Ms { get; set; }
    public double P99Ms { get; set; }

    public List<RequestResult> IndividualResults { get; set; } = new();
}
