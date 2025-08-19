using System.Text.Json.Nodes;
using InstanceMetadataProvider.Interfaces;

namespace InstanceMetadataProvider.Crawler;

internal sealed class CrawlerMetadataProvider(IImdsCrawler crawler) : IInstanceMetadataProvider
{
    public async Task<JsonObject> GetAllAsync()
    {
        var root = new JsonObject();

        var meta = await crawler.GetNodeAsync("/latest/meta-data/");
        if (meta is not null) root["meta-data"] = meta;
        
        return root;
    }

    public async Task<JsonNode?> GetAsync(string path)
    {
        return await crawler.GetNodeAsync($"/latest/meta-data/{path.TrimStart('/')}");
    }
}