namespace InstanceMetadataProvider.Options;

public sealed class ImdsOptions
{
    public string ImdsBaseUrl { get; set; } = "http://169.254.169.254";
    public string Root { get; set; } = "/latest";
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(2);
}