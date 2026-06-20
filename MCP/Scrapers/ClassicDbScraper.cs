using System.Text.Json;
using System.Text.Json.Serialization;
using AngleSharp.Parser.Html;
using Jint;
using MCP.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace MCP.Scrapers;

public class ClassicDbScraper
{
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _memoryCache;
    private readonly string _baseUrl;

    private static int[] ZoneTypeIds = { 0, 1, 2, 3, 6 }; // Continent, Dungeons, Raids, etc.
    private static int[] NPCTypeIds = { 1, 8, 2, 4, 5, 7, 9, 6, 10 };
    private static int[] QuestTypeIds = { 0, 1, 2, 3, 4, 5, 6, 9, 7 };
    private static string[] WeaponItemKeys = { "2.15", "2.13", "2.0", "2.4", "2.7", "2.6", "2.10", "2.1", "2.5", "2.8", "2.2", "2.18", "2.3", "2.16", "2.19", "2.20", "2.14" };
    private static string[] ArmorItemKeys = { "4.1", "4.2", "4.3", "4.4", "4.16", "4.6", "4.0", "4.8", "4.7", "4.9" };
    private static string[] GenericItemKeys = { "1", "0", "7", "6", "11", "9", "15", "12", "13" };

    private static string GetCacheKey(string id) => $"{nameof(ClassicDbScraper)}:{id}";
    private static JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
    };

    public ClassicDbScraper(
        HttpClient httpClient,
        IMemoryCache memoryCache,
        IConfiguration configuration
    )
    {
        _httpClient = httpClient;
        _memoryCache = memoryCache;
        _baseUrl = configuration["Scraper:ClassicDb"] ?? throw new InvalidOperationException("Scraper:ClassicDb has not been set!");
    }

    public async Task<IEnumerable<Zone>?> GetZones()
    {
        return await _memoryCache.GetOrCreateAsync(GetCacheKey(nameof(GetZones)), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(60);

            var zones = new List<Zone>();
            foreach (var zoneType in ZoneTypeIds)
            {
                var zonesForType = await GetDataInternal<Zone>($"{_baseUrl}?zones={zoneType}", source =>
                {
                    return $"function getData() {{ return JSON.stringify({source}); }}";
                });
                zones.AddRange(zonesForType);
            }

            return zones
                .DistinctBy(x => x.Id)
                .ToList();
        });
    }

    public async Task<IEnumerable<NPC>?> GetNPCs()
    {
        return await _memoryCache.GetOrCreateAsync(GetCacheKey(nameof(GetNPCs)), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(60);

            var npcs = new List<NPC>();
            var zones = await GetZones();

            foreach (var npcType in NPCTypeIds)
            {
                var npcsForType = await GetDataInternal<NPC>($"{_baseUrl}?npcs&filter=type=[{npcType}]", source =>
                {
                    return
                    """
                    function getData() 
                    {  
                        let data = XYZ.map(a => 
                        { 
                            if (a.location == null)
                                a.location = null;
                            else if (typeof(a.location) == "number")
                                a.location = [a.location];
                            return a;
                        });
                        return JSON.stringify(data);
                    }
                    """.Replace("XYZ", source);
                });
                npcs.AddRange(npcsForType);
            }

            return npcs
                .DistinctBy(x => x.Id)
                .Select(n =>
                {
                    var location = n.Location?.FirstOrDefault();
                    n.Zone = !location.HasValue ? null : zones?.FirstOrDefault(z => z.Id == location.Value)?.Name ?? null;
                    return n;
                })
                .ToList();
        });
    }

    public async Task<IEnumerable<Quest>?> GetQuests()
    {
        return await _memoryCache.GetOrCreateAsync(GetCacheKey(nameof(GetQuests)), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(60);

            var quests = new List<Quest>();
            var zones = await GetZones();

            foreach (var questType in QuestTypeIds)
            {
                // Eastern Kingdom & Kalimdor -> do deeper scan to ensure we fetch all quests, if zones is empty/null we just fetch the general quests found for the entire continent.
                if (zones is not null && zones.Any() && (questType == 0 || questType == 1))
                {
                    var zonesToScan = zones
                        .Where(x => x.Category == questType)
                        .ToList();

                    if (zonesToScan.Count > 0)
                    {
                        foreach (var zone in zonesToScan)
                        {
                            var questsForZone = await GetDataInternal<Quest>($"{_baseUrl}?quests={questType}.{zone.Id}", source =>
                            {
                                return
                                """
                                function getData() 
                                {  
                                    let data = XYZ.map(a => 
                                    {
                                        a["zone"] = "AAA";
                                        return a;
                                    });
                                    return JSON.stringify(data);
                                }
                                """
                                .Replace("XYZ", source)
                                .Replace("AAA", zone.Name);
                            });
                            quests.AddRange(questsForZone);
                        }
                        continue;
                    }
                }

                var questsForType = await GetDataInternal<Quest>($"{_baseUrl}?quests={questType}", source =>
                {
                    return $"function getData() {{ return JSON.stringify({source}); }}";
                });
                quests.AddRange(questsForType);
            }

            return quests
                .DistinctBy(x => x.Id)
                .ToList();
        });
    }

    public async Task<IEnumerable<Comment>?> GetComments(string path)
    {
        return await _memoryCache.GetOrCreateAsync(GetCacheKey($"{nameof(GetComments)}:{path.ToLower()}"), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);

            var scriptFunc = (string source) =>
            {
                return
                """
                function getData() 
                {
                    XYZ
                    return JSON.stringify(allCommentz);
                }
                """.Replace("XYZ", source);
            };

            var commentParseFunc = (string source, Func<string, string> jsCallbackScript) =>
            {
                var key = "var g_pageInfo";
                var indexStart = source.IndexOf(key);

                if (indexStart == -1)
                    return null;

                source = source[0..indexStart].Trim();

                var jsScript = jsCallbackScript(source);
                if (string.IsNullOrEmpty(jsScript))
                    return null;

                using var jsEngine = new Engine().Execute(jsScript);
                var jsonData = jsEngine.Invoke("getData");

                if (jsonData is null)
                    return null;

                var output = jsonData.AsString();
                return JsonSerializer.Deserialize<List<Comment>>(output, JsonOptions);
            };

            var comments = await GetDataInternal($"{_baseUrl}?{path}", "allCommentz", scriptFunc, commentParseFunc);

            return comments
                .OrderByDescending(c => c.Date)
                .ThenByDescending(c => c.Rating)
                .ToList();
        });
    }

    public async Task<IEnumerable<Item>> GetItems()
    {
        var weapons = (await GetWeaponItems()) ?? [];
        var armor = (await GetArmorItems()) ?? [];
        var generic = (await GetGenericItems()) ?? [];

        var items = new List<Item>();
        items.AddRange(weapons);
        items.AddRange(armor);
        items.AddRange(generic);

        return items;
    }

    public async Task<IEnumerable<Item>?> GetWeaponItems()
    {
        return await GetItems(GetCacheKey(nameof(GetWeaponItems)), WeaponItemKeys);
    }

    public async Task<IEnumerable<Item>?> GetArmorItems()
    {
        return await GetItems(GetCacheKey(nameof(GetArmorItems)), ArmorItemKeys);
    }

    public async Task<IEnumerable<Item>?> GetGenericItems()
    {
        return await GetItems(GetCacheKey(nameof(GetGenericItems)), GenericItemKeys);
    }

    private async Task<IEnumerable<Item>?> GetItems(string cacheKey, string[] keys)
    {
        return await _memoryCache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(60);

            var items = new List<Item>();
            foreach (var itemType in keys)
            {
                var itemsForType = await GetDataInternal<Item>($"{_baseUrl}?items={itemType}", source =>
                {
                    return $"function getData() {{ return JSON.stringify({source}); }}";
                });
                items.AddRange(itemsForType);
            }

            return items
                .DistinctBy(x => x.Id)
                .ToList();
        });
    }

    private async Task<List<T>> GetDataInternal<T>(string path, Func<string, string> jsCallbackScript)
    {
        return await GetDataInternal<T>(path, "Listview", jsCallbackScript, ParseData<T>);
    }

    private async Task<List<T>> GetDataInternal<T>(string path, string keyword, Func<string, string> jsCallbackScript, Func<string, Func<string, string>, List<T>?> parseFunction)
    {
        using var request = await _httpClient.GetAsync(path);

        if (!request.IsSuccessStatusCode)
            return [];

        var content = await request.Content.ReadAsStringAsync();

        // parse content 
        var parser = new HtmlParser();
        using var document = await parser.ParseAsync(content);

        foreach (var script in document.Scripts)
        {
            if (!script.InnerHtml.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                continue;

            var output = parseFunction(script.InnerHtml, jsCallbackScript);
            if (output is null)
                return [];

            return output;
        }

        return [];
    }

    private static List<T>? ParseData<T>(string source, Func<string, string> jsCallbackScript)
    {
        var key = "data:";
        var indexStart = source.IndexOf(key);

        if (indexStart == -1)
            return null;

        source = source
            .Substring(indexStart + key.Length)
            .Replace("});", "")
            .Trim();

        var jsScript = jsCallbackScript(source);
        if (string.IsNullOrEmpty(jsScript))
            return null;

        using var jsEngine = new Engine().Execute(jsScript);
        var jsonData = jsEngine.Invoke("getData");

        if (jsonData is null)
            return null;

        var output = jsonData.AsString();
        return JsonSerializer.Deserialize<List<T>>(output, JsonOptions);
    }
}