using System.Text;

namespace InstanceMetadataProvider.Crawler;

internal static class PathUtils
{
    internal static bool IsDirectoryPath(string path)
        => path.EndsWith("/");

    internal static string NormalizeJoin(string basePath, string child)
    {
        if (string.IsNullOrEmpty(basePath)) return "/" + child.TrimStart('/');
        
        var sb = new StringBuilder();
        sb.Append(basePath.StartsWith('/') ? basePath : "/" + basePath);
        
        if (!sb.ToString().EndsWith('/')) sb.Append('/');
        
        sb.Append(child.TrimStart('/'));
        
        return sb.ToString().Replace("//", "/");
    }

    internal static IEnumerable<string> SplitListing(string listing)
        => listing.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}