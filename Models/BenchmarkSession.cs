namespace PindahLatencyTest.Models;

public class BenchmarkSession
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<string> Urls { get; set; } = new();
}
