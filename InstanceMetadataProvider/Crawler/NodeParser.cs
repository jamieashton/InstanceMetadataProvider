using System.Text.Json.Nodes;
using InstanceMetadataProvider.Interfaces;

namespace InstanceMetadataProvider.Crawler;

internal sealed class NodeParser : INodeParser
{
    public JsonNode? TryParseJson(string value)
    {
        try
        {
            var t = value.Trim();
            if (!((t.StartsWith("{") && t.EndsWith("}")) || (t.StartsWith("[") && t.EndsWith("]"))))
                return null;
            return JsonNode.Parse(t);
        }
        catch
        {
            return null;
        }
    }
}