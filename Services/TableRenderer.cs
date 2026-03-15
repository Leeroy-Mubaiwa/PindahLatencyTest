using Spectre.Console;
using PindahLatencyTest.Models;

namespace PindahLatencyTest.Services;

public static class TableRenderer
{
    public static void Render(List<BenchmarkResult> results)
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .Title("[bold white on blue] API Latency Comparison Results [/]")
            .Caption("[grey]All latencies are in milliseconds (ms)[/]");

        table.AddColumn("Endpoint");
        table.AddColumn(new TableColumn("Req").Centered());
        table.AddColumn(new TableColumn("Success").Centered());
        table.AddColumn(new TableColumn("Avg").RightAligned());
        table.AddColumn(new TableColumn("Min").RightAligned());
        table.AddColumn(new TableColumn("Max").RightAligned());
        table.AddColumn(new TableColumn("Median").RightAligned());
        table.AddColumn(new TableColumn("P95").RightAligned());
        table.AddColumn(new TableColumn("P99").RightAligned());

        foreach (var res in results)
        {
            table.AddRow(
                res.Endpoint,
                res.TotalRequests.ToString(),
                res.SuccessfulRequests == res.TotalRequests ? $"[green]{res.SuccessfulRequests}[/]" : $"[yellow]{res.SuccessfulRequests}/{res.TotalRequests}[/]",
                res.AverageLatencyMs.ToString("F0"),
                res.MinLatencyMs.ToString("F0"),
                res.MaxLatencyMs.ToString("F0"),
                res.MedianLatencyMs.ToString("F0"),
                res.P95Ms.ToString("F0"),
                res.P99Ms.ToString("F0")
            );
        }

        AnsiConsole.Write(table);

        var fastest = results.OrderBy(r => r.AverageLatencyMs).First();
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"[bold green]FASTEST ENDPOINT:[/] [white]{fastest.Endpoint}[/] (avg {fastest.AverageLatencyMs:F0} ms)");
    }
}
