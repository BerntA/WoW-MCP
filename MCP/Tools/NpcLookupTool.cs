using System.ComponentModel;
using MCP.Scrapers;
using ModelContextProtocol.Server;

namespace MCP.Tools;

[McpServerToolType]
public static class NpcLookupTool
{
    [McpServerTool, Description("Search for WoW Classic NPCs. All filters are optional and combinable.")]
    public static async Task<string> SearchNpcs(
        ClassicDbScraper scraper,
        [Description("Partial or full npc name")] string? name = null,
        [Description("Minimum npc level")] int? minLevel = null,
        [Description("Maximum npc level")] int? maxLevel = null,
        [Description("Partial or full location")] string? location = null
    )
    {
        return await FilterNPCs(
            scraper,
            name,
            minLevel,
            maxLevel,
            location
        );
    }

    private static async Task<string> FilterNPCs(ClassicDbScraper scraper, string? name, int? levelMin, int? levelMax, string? location)
    {
        var npcs = await scraper.GetNPCs();
        var zones = await scraper.GetZones();

        if (!string.IsNullOrEmpty(name))
            npcs = npcs?.Where(q => q.Name.Contains(name, StringComparison.OrdinalIgnoreCase));

        if (levelMin.HasValue)
            npcs = npcs?.Where(q => q.MinLevel >= levelMin.Value);

        if (levelMax.HasValue)
            npcs = npcs?.Where(q => q.MaxLevel <= levelMax.Value);

        if (!string.IsNullOrEmpty(location))
            npcs = npcs?.Where(q => !string.IsNullOrEmpty(q.Zone) && q.Zone.Contains(location, StringComparison.OrdinalIgnoreCase));

        return npcs is null || !npcs.Any()
            ? "No NPCs found."
            : string.Join("\n", npcs.Select(q => $"[{q.Id}] {q.Name} {q.Zone} (Level {q.MinLevel} - {q.MaxLevel})"));
    }
}