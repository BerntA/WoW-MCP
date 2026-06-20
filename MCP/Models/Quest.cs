using System.Text.Json.Serialization;

namespace MCP.Models;

public class Quest
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Level { get; set; }
    public int ReqLevel { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Faction Side { get; set; }

    public int Xp { get; set; }
    public int Category { get; set; }
    public int Category2 { get; set; }
    public int Type { get; set; }

    public string? Zone { get; set; }
}