using MCP.Scrapers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace MCP.Tests.Scrapers;

public class ClassicDbScraperTests
{
    private static ClassicDbScraper CreateScraper()
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Scraper:ClassicDb"] = "https://classicdb.ch"
            })
            .Build();
        var httpClient = new HttpClient()
        {
            Timeout = TimeSpan.FromSeconds(10)
        };
        return new ClassicDbScraper(httpClient, cache, config);
    }

    [Fact]
    public async Task GetZonesTest()
    {
        var scraper = CreateScraper();
        var result = await scraper.GetZones();
        Assert.NotNull(result);
        Assert.NotEmpty(result);
    }

    [Fact]
    public async Task GetNPCsTest()
    {
        var scraper = CreateScraper();
        var result = await scraper.GetNPCs();
        Assert.NotNull(result);
        Assert.NotEmpty(result);
    }

    [Fact]
    public async Task GetQuestsTest()
    {
        var scraper = CreateScraper();
        var result = await scraper.GetQuests();
        Assert.NotNull(result);
        Assert.NotEmpty(result);
    }

    [Fact]
    public async Task GetItemsTest()
    {
        var scraper = CreateScraper();

        var weaponItems = await scraper.GetWeaponItems();
        Assert.NotNull(weaponItems);
        Assert.NotEmpty(weaponItems);

        var armorItems = await scraper.GetArmorItems();
        Assert.NotNull(armorItems);
        Assert.NotEmpty(armorItems);

        var genericItems = await scraper.GetGenericItems();
        Assert.NotNull(genericItems);
        Assert.NotEmpty(genericItems);
    }

    [Fact]
    public async Task GetCommentsForNPCTest()
    {
        var scraper = CreateScraper();
        var comments = await scraper.GetComments("npc=14340#comments");
        Assert.NotNull(comments);
        Assert.NotEmpty(comments);
    }
}