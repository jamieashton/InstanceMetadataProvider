using System.Text.Json.Nodes;

namespace InstanceMetadataProvider.Interfaces;

public interface IInstanceMetadataProvider
{
    /// <summary>
    /// Fetch the entire instance metadata document (all available keys).
    /// </summary>
    Task<JsonObject> GetAllAsync();

    /// <summary>
    /// Fetch a specific subtree or leaf value from instance metadata.
    /// Path examples: "meta-data/instance-id", "meta-data/network/interfaces/macs/".
    /// </summary>
    Task<JsonNode?> GetAsync(string path);
}