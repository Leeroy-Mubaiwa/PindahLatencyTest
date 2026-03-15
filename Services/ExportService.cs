using System.Text.Json;
using PindahLatencyTest.Models;

namespace PindahLatencyTest.Services;

public static class ExportService
{
    public static void ExportToJson(List<BenchmarkResult> results, string filePath)
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        string json = JsonSerializer.Serialize(results, options);
        File.WriteAllText(filePath, json);
    }

    public static void ExportToCsv(List<BenchmarkResult> results, string filePath)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Endpoint,TotalRequests,SuccessfulRequests,AvgMs,MinMs,MaxMs,MedianMs,P95Ms,P99Ms");
        
        foreach (var r in results)
        {
            sb.AppendLine($"{r.Endpoint},{r.TotalRequests},{r.SuccessfulRequests},{r.AverageLatencyMs:F2},{r.MinLatencyMs:F2},{r.MaxLatencyMs:F2},{r.MedianLatencyMs:F2},{r.P95Ms:F2},{r.P99Ms:F2}");
        }
        
        File.WriteAllText(filePath, sb.ToString());
    }
}
