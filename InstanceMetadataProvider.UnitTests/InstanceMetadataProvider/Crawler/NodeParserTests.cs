using InstanceMetadataProvider.Crawler;

namespace InstanceMetadata.Tests.InstanceMetadataProvider.Crawler;

public class NodeParserTests
{
    [Theory]
    [InlineData("{\"a\":1}")]
    [InlineData("[1,2,3]")]
    public void Parses_Json(string input)
    {
        var p = new NodeParser();
        var node = p.TryParseJson(input);
        Assert.NotNull(node);
    }

    [Theory]
    [InlineData("plain text")]
    [InlineData(" ami-123 ")]
    public void Returns_Null_For_NonJson(string input)
    {
        var p = new NodeParser();
        var node = p.TryParseJson(input);
        Assert.Null(node);
    }
}