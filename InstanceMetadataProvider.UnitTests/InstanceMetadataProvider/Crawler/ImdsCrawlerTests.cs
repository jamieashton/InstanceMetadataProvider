using System.Text.Json.Nodes;
using InstanceMetadataProvider.Crawler;
using InstanceMetadataProvider.Interfaces;
using NSubstitute;

namespace InstanceMetadata.Tests.InstanceMetadataProvider.Crawler;

public class ImdsCrawlerTests
{
    [Fact]
    public async Task Traverses_Directory_And_Leaf()
    {
        var http = Substitute.For<IImdsHttp>();
        var parser = Substitute.For<INodeParser>();

        http.GetStringAsync("/latest/meta-data/").Returns("instance-id\nami-id/\n");
        http.GetStringAsync("/latest/meta-data/instance-id").Returns("i-123");
        http.GetStringAsync("/latest/meta-data/ami-id/").Returns("foo\n");
        http.GetStringAsync("/latest/meta-data/ami-id/foo").Returns("ami-xyz");

        parser.TryParseJson(Arg.Any<string>()).Returns(_ => null);

        var sut = new ImdsCrawler(http, parser);
        var node = await sut.GetNodeAsync("/latest/meta-data/");

        Assert.NotNull(node);
        var obj = Assert.IsType<JsonObject>(node);
        Assert.Equal("i-123", (string?)obj["instance-id"]);
        Assert.Equal("ami-xyz", (string?)obj["ami-id"]!["foo"]);
    }
}