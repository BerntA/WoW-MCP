using System.ComponentModel;
using MCP.Scrapers;
using ModelContextProtocol.Server;

namespace MCP.Tools;

[McpServerToolType]
public static class ZoneLookupTool
{
    [McpServerTool, Description("List WoW Classic zones, optionally filtered by level range")]
    public static async Task<string> SearchZones(
        ClassicDbScraper scraper,
        [Description("Minimum player level (optional)")] int? minLevel = null,
        [Description("Maximum player level (optional)")] int? maxLevel = null
    )
    {
        var zones = await scraper.GetZones();

        if (zones is null)
            return string.Empty;

        if (minLevel.HasValue)
            zones = zones.Where(z => z.MinLevel >= minLevel.Value);

        if (maxLevel.HasValue)
            zones = zones.Where(z => z.MaxLevel <= maxLevel.Value);

        return string.Join("\n", zones.Select(q => $"[{q.Id}] {q.Name}"));
    }
}