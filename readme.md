# WoW Classic MCP Server

A .NET MCP (Model Context Protocol) server that provides World of Warcraft Classic data from [ClassicDB](https://classicdb.ch).

## Features

This MCP server exposes four tools for querying WoW Classic data:

| Tool | Description | Filters |
|------|-------------|---------|
| `SearchItems` | Search for items | name, level range, type (Weapon/Armor/Generic) |
| `SearchQuests` | Search for quests | name, level range, faction, location |
| `SearchNpcs` | Search for NPCs | name, level range, location |
| `SearchZones` | List zones | level range |

## Project Structure

```
MCP/
├── Program.cs                  ← MCP host setup (stdio transport)
├── appsettings.json            ← Configuration (ClassicDB URL)
├── Tools/
│   ├── ItemLookupTool.cs
│   ├── NpcLookupTool.cs
│   ├── QuestLookupTool.cs
│   └── ZoneLookupTool.cs
├── Scrapers/
│   └── ClassicDbScraper.cs     ← HTTP + HTML parsing
└── Models/
    ├── Item.cs
    ├── NPC.cs
    ├── Quest.cs
    ├── Zone.cs
    └── Faction.cs
```

## Dependencies

- [ModelContextProtocol](https://www.nuget.org/packages/ModelContextProtocol) — MCP SDK for .NET
- [AngleSharp](https://anglesharp.dev) — HTML parsing
- [Jint](https://github.com/sebastienros/jint) — JavaScript interpreter for parsing embedded data
- Microsoft.Extensions.Caching.Memory — In-memory caching (1 hour TTL)

## Running

```bash
cd MCP
dotnet run
```

The server uses stdio transport — suitable for VS Code or Claude Desktop integration.

### VS Code MCP Configuration

Add to your VS Code settings:

```json
{
  "mcp": {
    "servers": {
      "wow-mcp": {
        "type": "stdio",
        "command": "dotnet",
        "args": ["run", "--project", "/path/to/MCP"]
      }
    }
  }
}
```

### Docker

```bash
docker compose up --build
```

## Example Prompts

- "Find all quests in Westfall for level 10-15"
- "Search for leather armor around level 30"
- "What NPCs are in Stranglethorn Vale?"
- "List all zones for a level 40 character"

## Testing

```bash
cd MCP.Tests
dotnet test
```

