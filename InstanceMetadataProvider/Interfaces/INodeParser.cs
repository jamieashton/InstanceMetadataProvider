using System.Text.Json.Nodes;

namespace InstanceMetadataProvider.Interfaces;

internal interface INodeParser
{
    internal JsonNode? TryParseJson(string value);
}