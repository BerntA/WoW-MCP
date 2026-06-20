using System.ComponentModel;
using MCP.Models;
using MCP.Scrapers;
using ModelContextProtocol.Server;

namespace MCP.Tools;

[McpServerToolType]
public static class QuestLookupTool
{
    [McpServerTool, Description("Search for WoW Classic quests. All filters are optional and combinable.")]
    public static async Task<string> SearchQuests(
        ClassicDbScraper scraper,
        [Description("Partial or full quest name")] string? name = null,
        [Description("Minimum player level")] int? minLevel = null,
        [Description("Maximum player level")] int? maxLevel = null,
        [Description("Faction: Alliance, Horde, or Both")] string? faction = null,
        [Description("Partial or full location")] string? location = null
    )
    {
        return await FilterQuests(
            scraper,
            name,
            minLevel,
            maxLevel,
            string.IsNullOrEmpty(faction) ? null : Enum.TryParse<Faction>(faction, true, out var gameFaction) ? gameFaction : null,
            location
        );
    }

    private static async Task<string> FilterQuests(ClassicDbScraper scraper, string? name, int? levelMin, int? levelMax, Faction? side, string? location)
    {
        var quests = await scraper.GetQuests();

        if (!string.IsNullOrEmpty(name))
            quests = quests?.Where(q => q.Name.Contains(name, StringComparison.OrdinalIgnoreCase));

        if (levelMin.HasValue)
            quests = quests?.Where(q => q.ReqLevel >= levelMin.Value);

        if (levelMax.HasValue)
            quests = quests?.Where(q => q.ReqLevel <= levelMax.Value);

        if (side.HasValue)
            quests = quests?.Where(q => q.Side == side.Value);

        if (!string.IsNullOrEmpty(location))
            quests = quests?.Where(q => !string.IsNullOrEmpty(q.Zone) && q.Zone.Contains(location, StringComparison.OrdinalIgnoreCase));

        return quests is null || !quests.Any()
            ? "No quests found."
            : string.Join("\n", quests.Select(q => $"[{q.Id}] {q.Name} (Level {q.Level}, Req {q.ReqLevel})"));
    }
}