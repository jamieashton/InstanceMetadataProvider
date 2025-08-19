using System.Text.Json.Nodes;

namespace InstanceMetadataProvider.Interfaces;

internal interface IImdsCrawler
{
    internal Task<JsonNode?> GetNodeAsync(string path);
}