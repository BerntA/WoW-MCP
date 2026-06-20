using System.ComponentModel;
using System.Text;
using MCP.Models;
using MCP.Scrapers;
using ModelContextProtocol.Server;

namespace MCP.Tools;

[McpServerToolType]
public static class CommentLookupTool
{
    [McpServerTool, Description("Search for WoW Classic NPC comments.")]
    public static async Task<string> SearchNPCComments(
        ClassicDbScraper scraper,
        [Description("Partial or full npc name")] string name
    )
    {
        return await FilterCommentsByType(
            scraper,
            name,
            ObjectType.NPC
        );
    }

    [McpServerTool, Description("Search for WoW Classic quest comments.")]
    public static async Task<string> SearchQuestComments(
        ClassicDbScraper scraper,
        [Description("Partial or full quest name")] string name
    )
    {
        return await FilterCommentsByType(
            scraper,
            name,
            ObjectType.QUEST
        );
    }

    [McpServerTool, Description("Search for WoW Classic item comments.")]
    public static async Task<string> SearchItemComments(
        ClassicDbScraper scraper,
        [Description("Partial or full item name")] string name
    )
    {
        return await FilterCommentsByType(
            scraper,
            name,
            ObjectType.ITEM
        );
    }

    [McpServerTool, Description("Search for WoW Classic zone comments.")]
    public static async Task<string> SearchZoneComments(
        ClassicDbScraper scraper,
        [Description("Partial or full zone name")] string name
    )
    {
        return await FilterCommentsByType(
            scraper,
            name,
            ObjectType.ZONE
        );
    }

    private static async Task<string> FilterCommentsByType(ClassicDbScraper scraper, string name, ObjectType type)
    {
        var targetId = string.Empty;

        switch (type)
        {
            case ObjectType.NPC:
                {
                    var npcs = await scraper.GetNPCs();
                    targetId = npcs?.FirstOrDefault(n => n.Name.Contains(name, StringComparison.OrdinalIgnoreCase))?.Id.ToString();
                    break;
                }

            case ObjectType.QUEST:
                {
                    var quests = await scraper.GetQuests();
                    targetId = quests?.FirstOrDefault(n => n.Name.Contains(name, StringComparison.OrdinalIgnoreCase))?.Id;
                    break;
                }

            case ObjectType.ITEM:
                {
                    var items = await scraper.GetItems();
                    targetId = items?.FirstOrDefault(n => n.Name.Contains(name, StringComparison.OrdinalIgnoreCase))?.Id.ToString();
                    break;
                }

            case ObjectType.ZONE:
                {
                    var zones = await scraper.GetZones();
                    targetId = zones?.FirstOrDefault(n => n.Name.Contains(name, StringComparison.OrdinalIgnoreCase))?.Id.ToString();
                    break;
                }
        }

        if (string.IsNullOrEmpty(targetId))
            return "No comments found, unable to determine target id.";

        var comments = await scraper.GetComments($"{type.ToString().ToLower()}={targetId}#comments");

        return comments is null || !comments.Any()
            ? "No comments found."
            : string.Join(
                "", comments.Select(c =>
            {
                var sb = new StringBuilder();
                sb.Append($"{c.User}, {c.Date}: {c.Body}\n");

                foreach (var reply in c.Replies.OrderByDescending(r => r.Rating))
                    sb.Append($"\t{reply.UserName}, {reply.CreationDate}: {reply.Body}\n");

                return sb.ToString();
            }));
    }
}