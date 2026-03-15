using System.Diagnostics;
using PindahLatencyTest.Models;

namespace PindahLatencyTest.Services;

public class EndpointBenchmark
{
    private readonly HttpClient _httpClient;
    private readonly string _url;
    private readonly int _requestCount;
    private readonly int _concurrency;
    private readonly TimeSpan _timeout;

    public EndpointBenchmark(HttpClient httpClient, string url, int requestCount, int concurrency, int timeoutSeconds)
    {
        _httpClient = httpClient;
        _url = url;
        _requestCount = requestCount;
        _concurrency = concurrency;
        _timeout = TimeSpan.FromSeconds(timeoutSeconds);
    }

    public async Task<BenchmarkResult> RunAsync(Action<int>? onProgress = null)
    {
        var results = new List<RequestResult>();
        var semaphore = new SemaphoreSlim(_concurrency);
        var tasks = new List<Task>();
        int completedCount = 0;
        object lockObject = new();

        for (int i = 0; i < _requestCount; i++)
        {
            await semaphore.WaitAsync();
            tasks.Add(Task.Run(async () =>
            {
                try
                {
                    var result = await ExecuteRequestWithRetryAsync();
                    lock (lockObject)
                    {
                        results.Add(result);
                        completedCount++;
                        onProgress?.Invoke(completedCount);
                    }
                }
                finally
                {
                    semaphore.Release();
                }
            }));
        }

        await Task.WhenAll(tasks);
        return StatisticsCalculator.Calculate(_url, results);
    }

    private async Task<RequestResult> ExecuteRequestWithRetryAsync()
    {
        // Primary attempt
        var result = await ExecuteSingleRequestAsync();
        if (result.IsSuccess) return result;

        // One retry on failure
        return await ExecuteSingleRequestAsync();
    }

    private async Task<RequestResult> ExecuteSingleRequestAsync()
    {
        var sw = Stopwatch.StartNew();
        try
        {
            using var cts = new CancellationTokenSource(_timeout);
            var response = await _httpClient.GetAsync(_url, HttpCompletionOption.ResponseHeadersRead, cts.Token);
            sw.Stop();
            
            return new RequestResult(response.IsSuccessStatusCode, sw.Elapsed.TotalMilliseconds);
        }
        catch (OperationCanceledException)
        {
            sw.Stop();
            return new RequestResult(false, sw.Elapsed.TotalMilliseconds, "Timeout");
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new RequestResult(false, sw.Elapsed.TotalMilliseconds, ex.Message);
        }
    }
}
