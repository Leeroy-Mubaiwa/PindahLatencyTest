using Spectre.Console;
using PindahLatencyTest.Services;

namespace PindahLatencyTest;

class Program
{
    static async Task<int> Main(string[] args)
    {
        AnsiConsole.Write(new FigletText("Pindah Benchmark").Centered().Color(Color.Blue));
        AnsiConsole.MarkupLine("[bold blue]API Latency Benchmarking Tool v1.0[/]");
        AnsiConsole.WriteLine();

        if (args.Contains("--help"))
        {
            ShowHelp();
            return 0;
        }

        var urls = new List<string>();
        int requests = 100;
        int concurrency = 5;
        int timeout = 10;
        string? csvExport = null;
        string? jsonExport = null;

        var dbService = new DatabaseService();

        try
        {
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--urls":
                        i++;
                        while (i < args.Length && !args[i].StartsWith("--"))
                        {
                            urls.Add(args[i]);
                            i++;
                        }
                        i--;
                        break;
                    case "--load":
                        var sessionName = args[++i];
                        var session = dbService.GetSessions().FirstOrDefault(s => s.Name.Equals(sessionName, StringComparison.OrdinalIgnoreCase));
                        if (session != null) urls.AddRange(session.Urls);
                        else AnsiConsole.MarkupLine($"[red]Warning:[/] Session '{sessionName}' not found.");
                        break;
                    case "--requests":
                        requests = int.Parse(args[++i]);
                        break;
                    case "--concurrency":
                        concurrency = int.Parse(args[++i]);
                        break;
                    case "--timeout":
                        timeout = int.Parse(args[++i]);
                        break;
                    case "--csv":
                        csvExport = args[++i];
                        break;
                    case "--json":
                        jsonExport = args[++i];
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Error parsing arguments:[/] {ex.Message}");
            return 1;
        }

        // Interactive URL input if none provided
        if (urls.Count == 0)
        {
            var savedSessions = dbService.GetSessions();
            if (savedSessions.Any())
            {
                var choice = AnsiConsole.Prompt(
                    new SelectionPrompt<string>()
                        .Title("[bold yellow]Choose a saved session or start fresh:[/]")
                        .AddChoices(new[] { "New Session" }.Concat(savedSessions.Select(s => $"Load: {s.Name} ({s.Urls.Count} URLs)"))));

                if (choice != "New Session")
                {
                    var selectedSessionName = choice.Split(": ")[1].Split(" (")[0];
                    urls.AddRange(savedSessions.First(s => s.Name == selectedSessionName).Urls);
                    AnsiConsole.MarkupLine($"[green]Loaded session:[/] {selectedSessionName}");
                }
            }

            if (urls.Count == 0)
            {
                AnsiConsole.MarkupLine("[yellow]No URLs provided. Entering interactive mode...[/]");
                AnsiConsole.MarkupLine("[grey]Type a URL and press Enter. Type [bold white]'done'[/] to finish.[/]");
                
                while (true)
                {
                    var input = AnsiConsole.Ask<string>("[bold blue]Add URL:[/]").Trim();
                    
                    if (input.Equals("done", StringComparison.OrdinalIgnoreCase))
                    {
                        if (urls.Count == 0)
                        {
                            AnsiConsole.MarkupLine("[red]Please add at least one URL.[/]");
                            continue;
                        }
                        break;
                    }

                    if (Uri.TryCreate(input, UriKind.Absolute, out var uriResult) && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps))
                    {
                        urls.Add(input);
                        AnsiConsole.MarkupLine($"[green]Added:[/] {input} [grey](Total: {urls.Count})[/]");
                    }
                    else
                    {
                        AnsiConsole.MarkupLine("[red]Invalid URL.[/]");
                    }
                }

                if (AnsiConsole.Confirm("Would you like to save this session for later?"))
                {
                    var name = AnsiConsole.Ask<string>("Enter a name for this session:");
                    dbService.SaveSession(name, urls);
                    AnsiConsole.MarkupLine($"[green]Session '{name}' saved to SQLite![/]");
                }
            }
            AnsiConsole.WriteLine();
        }

        AnsiConsole.Status()
            .Start("[bold green]Initializing benchmark settings...[/]", ctx => 
            {
                AnsiConsole.MarkupLine($"[grey]Targets:[/] {urls.Count} endpoints");
                AnsiConsole.MarkupLine($"[grey]Requests:[/] {requests} per endpoint");
                AnsiConsole.MarkupLine($"[grey]Concurrency:[/] {concurrency} parallel requests");
                AnsiConsole.MarkupLine($"[grey]Timeout:[/] {timeout}s");
            });

        AnsiConsole.WriteLine();

        var runner = new BenchmarkRunner(urls, requests, concurrency, timeout);
        var results = await runner.RunAllAsync();

        AnsiConsole.WriteLine();
        TableRenderer.Render(results);

        if (!string.IsNullOrEmpty(csvExport))
        {
            ExportService.ExportToCsv(results, csvExport);
            AnsiConsole.MarkupLine($"[green]Results exported to CSV:[/] {csvExport}");
        }

        if (!string.IsNullOrEmpty(jsonExport))
        {
            ExportService.ExportToJson(results, jsonExport);
            AnsiConsole.MarkupLine($"[green]Results exported to JSON:[/] {jsonExport}");
        }

        return 0;
    }

    static void ShowHelp()
    {
        var table = new Table().NoBorder();
        table.AddColumn("Parameter");
        table.AddColumn("Description");

        table.AddRow("--urls", "Space-separated list of URLs to benchmark");
        table.AddRow("--load", "Load a saved benchmark session by name");
        table.AddRow("--requests", "Number of requests per endpoint (default: 100)");
        table.AddRow("--concurrency", "Max parallel requests (default: 5)");
        table.AddRow("--timeout", "Request timeout in seconds (default: 10)");
        table.AddRow("--csv <path>", "Path to export results in CSV format");
        table.AddRow("--json <path>", "Path to export results in JSON format");

        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("Example:");
        AnsiConsole.MarkupLine("[blue]dotnet run --urls https://api1.com https://api2.com --requests 50 --concurrency 10[/]");
    }
}
