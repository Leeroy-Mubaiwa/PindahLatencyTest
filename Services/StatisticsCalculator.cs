using PindahLatencyTest.Models;

namespace PindahLatencyTest.Services;

public static class StatisticsCalculator
{
    public static BenchmarkResult Calculate(string endpoint, List<RequestResult> results)
    {
        var successfulResults = results.Where(r => r.IsSuccess).Select(r => r.DurationMs).OrderBy(d => d).ToList();
        var totalCount = results.Count;
        var successCount = results.Count(r => r.IsSuccess);
        var failCount = totalCount - successCount;

        if (successCount == 0)
        {
            return new BenchmarkResult
            {
                Endpoint = endpoint,
                TotalRequests = totalCount,
                SuccessfulRequests = 0,
                FailedRequests = failCount,
                IndividualResults = results
            };
        }

        var avg = successfulResults.Average();
        var min = successfulResults.First();
        var max = successfulResults.Last();
        var median = GetPercentile(successfulResults, 50);
        var p95 = GetPercentile(successfulResults, 95);
        var p99 = GetPercentile(successfulResults, 99);
        var stdDev = CalculateStandardDeviation(successfulResults, avg);

        return new BenchmarkResult
        {
            Endpoint = endpoint,
            TotalRequests = totalCount,
            SuccessfulRequests = successCount,
            FailedRequests = failCount,
            AverageLatencyMs = avg,
            MinLatencyMs = min,
            MaxLatencyMs = max,
            MedianLatencyMs = median,
            StdDevMs = stdDev,
            P95Ms = p95,
            P99Ms = p99,
            IndividualResults = results
        };
    }

    private static double GetPercentile(List<double> sortedData, double percentile)
    {
        if (sortedData.Count == 0) return 0;
        
        int index = (int)Math.Ceiling(percentile / 100.0 * sortedData.Count) - 1;
        return sortedData[Math.Max(0, index)];
    }

    private static double CalculateStandardDeviation(List<double> values, double average)
    {
        if (values.Count <= 1) return 0;
        double sum = values.Sum(d => Math.Pow(d - average, 2));
        return Math.Sqrt(sum / values.Count);
    }
}
