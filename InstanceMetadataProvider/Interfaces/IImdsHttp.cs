namespace InstanceMetadataProvider.Interfaces;

internal interface IImdsHttp
{
    internal Task InitializeAsync(); // acquire IMDSv2 token if possible
    internal Task<string?> GetStringAsync(string pathOrAbsoluteUrl);
}