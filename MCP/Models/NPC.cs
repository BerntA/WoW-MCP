using System.Text.Json.Serialization;

namespace MCP.Models;

public class NPC
{
    public int Id { get; set; }
    public string Name { get; set; }
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; }
    public List<int>? Location { get; set; }
    public int Type { get; set; }
    public int Classification { get; set; }
    public string Boss { get; set; }

    [JsonIgnore]
    public string? Zone { get; set; }
}