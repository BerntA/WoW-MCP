using System.ComponentModel;
using MCP.Models;
using MCP.Scrapers;
using ModelContextProtocol.Server;

namespace MCP.Tools;

[McpServerToolType]
public static class ItemLookupTool
{
    [McpServerTool, Description("Search for WoW Classic items. All filters are optional and combinable.")]
    public static async Task<string> SearchItems(
        ClassicDbScraper scraper,
        [Description("Partial or full item name")] string? name = null,
        [Description("Minimum player level")] int? minLevel = null,
        [Description("Maximum player level")] int? maxLevel = null,
        [Description("Type of item: (Weapon | Armor | Generic)")] string? itemType = null
    )
    {
        return await FilterItems(
            scraper,
            name,
            minLevel,
            maxLevel,
            itemType
        );
    }

    private static async Task<string> FilterItems(ClassicDbScraper scraper, string? name, int? levelMin, int? levelMax, string? itemType = null)
    {
        IEnumerable<Item>? items;

        if (string.IsNullOrEmpty(itemType))
            items = await scraper.GetGenericItems();
        else if (itemType.Equals("weapon", StringComparison.OrdinalIgnoreCase))
            items = await scraper.GetWeaponItems();
        else if (itemType.Equals("armor", StringComparison.OrdinalIgnoreCase))
            items = await scraper.GetArmorItems();
        else
            items = await scraper.GetGenericItems();

        if (!string.IsNullOrEmpty(name))
            items = items?.Where(q => q.Name.Contains(name, StringComparison.OrdinalIgnoreCase));

        if (levelMin.HasValue)
            items = items?.Where(q => q.ReqLevel >= levelMin.Value);

        if (levelMax.HasValue)
            items = items?.Where(q => q.ReqLevel <= levelMax.Value);

        return items is null || !items.Any()
            ? "No items found."
            : string.Join("\n", items.Select(q => $"[{q.Id}] {q.Name} (Level {q.Level}, Req {q.ReqLevel})"));
    }
}