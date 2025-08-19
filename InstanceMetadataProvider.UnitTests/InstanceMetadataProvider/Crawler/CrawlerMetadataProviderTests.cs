using System.Text.Json.Nodes;
using FluentAssertions;
using InstanceMetadataProvider.Crawler;
using InstanceMetadataProvider.Interfaces;
using NSubstitute;

namespace InstanceMetadata.Tests.InstanceMetadataProvider.Crawler
{
    public class CrawlerMetadataProviderTests
    {
        [Fact]
        public async Task GetAllAsync_WhenCrawlerReturnsNull_ReturnsEmptyRoot()
        {
            var crawler = Substitute.For<IImdsCrawler>();
            crawler.GetNodeAsync("/latest/meta-data/").Returns((JsonNode?)null);

            var sut = new CrawlerMetadataProvider(crawler);

            var result = await sut.GetAllAsync();

            result.Should().NotBeNull();
            result.Count.Should().Be(0);
            result.ContainsKey("meta-data").Should().BeFalse();

            await crawler.Received(1).GetNodeAsync("/latest/meta-data/");
        }

        [Fact]
        public async Task GetAllAsync_WhenCrawlerReturnsNode_PutsItUnderMetaDataKey()
        {
           var meta = new JsonObject
            {
                ["ami-id"] = "ami-1234567890abcdef0",
                ["instance-id"] = "i-0123456789abcdef0"
            };

            var crawler = Substitute.For<IImdsCrawler>();
            crawler.GetNodeAsync("/latest/meta-data/").Returns(meta);

            var sut = new CrawlerMetadataProvider(crawler);

            var result = await sut.GetAllAsync();

            result.Should().NotBeNull();
            result.ContainsKey("meta-data").Should().BeTrue();
            result["meta-data"].Should().BeSameAs(meta); // exact instance placed under the key
            result.Count.Should().Be(1);

            await crawler.Received(1).GetNodeAsync("/latest/meta-data/");
        }

        [Theory]
        [InlineData("hostname", "/latest/meta-data/hostname")]
        [InlineData("/hostname", "/latest/meta-data/hostname")]
        [InlineData("///hostname", "/latest/meta-data/hostname")]
        [InlineData("", "/latest/meta-data/")]
        [InlineData("/", "/latest/meta-data/")]
        public async Task GetAsync_AlwaysForwardsNormalizedPathToCrawler(string input, string expectedForwardedPath)
        {
            var expected = JsonValue.Create("ip-10-0-0-1.eu-west-1.compute.public")!;
            var crawler = Substitute.For<IImdsCrawler>();
            crawler.GetNodeAsync(expectedForwardedPath).Returns(expected);

            var sut = new CrawlerMetadataProvider(crawler);

            var result = await sut.GetAsync(input);

            result.Should().BeSameAs(expected);
            await crawler.Received(1).GetNodeAsync(expectedForwardedPath);
        }

        [Fact]
        public async Task GetAsync_WhenCrawlerReturnsNull_ReturnsNull()
        {
            var crawler = Substitute.For<IImdsCrawler>();
            crawler.GetNodeAsync("/latest/meta-data/security-groups").Returns((JsonNode?)null);

            var sut = new CrawlerMetadataProvider(crawler);

            var result = await sut.GetAsync("security-groups");

            result.Should().BeNull();
            await crawler.Received(1).GetNodeAsync("/latest/meta-data/security-groups");
        }
    }
}