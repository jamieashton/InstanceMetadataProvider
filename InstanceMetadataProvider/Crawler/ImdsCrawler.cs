using System.Text.Json.Nodes;
using InstanceMetadataProvider.Interfaces;

namespace InstanceMetadataProvider.Crawler;

internal sealed class ImdsCrawler : IImdsCrawler
{
    private readonly IImdsHttp _http;
    private readonly INodeParser _parser;

    public ImdsCrawler(IImdsHttp http, INodeParser parser)
    {
        _http = http;
        _parser = parser;
    }

    public async Task<JsonNode?> GetNodeAsync(string path)
    {
        await _http.InitializeAsync();
        
        // Node ends with `/` implies Directory-like. Try listing children; if it fails, attempt as a leaf.
        if (!PathUtils.IsDirectoryPath(path)) return await GetLeafAsync(path);
        
        var listing = await _http.GetStringAsync(path);
        if (listing is null)
        {
            // maybe IMDS returned a leaf despite '/'
            return await GetLeafAsync(path.TrimEnd('/'));
        }

        var obj = new JsonObject();
        // iterate list items and recursively get children
        foreach (var entry in PathUtils.SplitListing(listing))
        {
            var displayKey = entry.TrimEnd('/');
            var childPath = PathUtils.NormalizeJoin(path, entry);
            var node = await GetNodeAsync(childPath);
            if (node is not null)
                obj[displayKey] = node;
        }
        return obj;

    }

    internal async Task<string?> TryGetStringAsync(string path)
        => await _http.GetStringAsync(path);

    private async Task<JsonNode?> GetLeafAsync(string path)
    {
        var s = await _http.GetStringAsync(path);
        if (s is null) return null;
        return _parser.TryParseJson(s) ?? JsonValue.Create(s);
    }
}