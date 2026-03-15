using Spectre.Console;
using PindahLatencyTest.Models;

namespace PindahLatencyTest.Services;

public class BenchmarkRunner
{
    private readonly List<string> _urls;
    private readonly int _requests;
    private readonly int _concurrency;
    private readonly int _timeout;
    private readonly HttpClient _httpClient;

    public BenchmarkRunner(List<string> urls, int requests, int concurrency, int timeout)
    {
        _urls = urls;
        _requests = requests;
        _concurrency = concurrency;
        _timeout = timeout;
        
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "PindahLatencyTest/1.0");
    }

    public async Task<List<BenchmarkResult>> RunAllAsync()
    {
        var finalResults = new List<BenchmarkResult>();

        await AnsiConsole.Progress()
            .Columns(new ProgressColumn[] 
            {
                new TaskDescriptionColumn(),    // Task description
                new ProgressBarColumn(),        // Progress bar
                new PercentageColumn(),         // Percentage
                new RemainingTimeColumn(),      // Remaining time
                new SpinnerColumn(),            // Spinner
            })
            .StartAsync(async ctx =>
            {
                foreach (var url in _urls)
                {
                    var task = ctx.AddTask($"Benchmarking [blue]{url}[/]", maxValue: _requests);
                    var benchmark = new EndpointBenchmark(_httpClient, url, _requests, _concurrency, _timeout);
                    
                    var result = await benchmark.RunAsync(progress => 
                    {
                        task.Value = progress;
                    });
                    
                    finalResults.Add(result);
                    task.StopTask();
                }
            });

        return finalResults;
    }
}
