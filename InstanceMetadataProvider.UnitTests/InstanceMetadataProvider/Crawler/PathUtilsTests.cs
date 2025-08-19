using FluentAssertions;
using InstanceMetadataProvider.Crawler;

namespace InstanceMetadata.Tests.InstanceMetadataProvider.Crawler
{
    public class PathUtilsTests
    {
        [Theory]
        [InlineData("/", true)]
        [InlineData("/latest/meta-data/", true)]
        [InlineData("/latest/meta-data", false)]
        [InlineData("no/slash", false)]
        [InlineData("ends/with/slash/", true)]
        public void IsDirectoryPath_Works(string path, bool expected)
        {
            PathUtils.IsDirectoryPath(path).Should().Be(expected);
        }

        [Theory]
        // Empty base -> ensure single leading slash + child normalized
        [InlineData("", "child", "/child")]
        [InlineData("", "/child", "/child")]
        [InlineData("", "child/grand", "/child/grand")]
        [InlineData("", "/child/grand", "/child/grand")]

        // Base with/without leading slash, child with/without leading slash
        [InlineData("base", "child", "/base/child")]
        [InlineData("base/", "child", "/base/child")]
        [InlineData("/base", "child", "/base/child")]
        [InlineData("/base/", "child", "/base/child")]
        [InlineData("base", "/child", "/base/child")]
        [InlineData("/base", "/child", "/base/child")]

        // Preserve child trailing slash (directory-like child)
        [InlineData("/base", "child/", "/base/child/")]
        [InlineData("/base/", "/child/", "/base/child/")]

        // Collapse accidental double slashes in the middle
        [InlineData("/base/", "/child/grand", "/base/child/grand")]
        [InlineData("/base//", "/child//grand", "/base/child/grand")] // Replace("//","/") collapses all
        public void NormalizeJoin_ComposesCorrectly(string basePath, string child, string expected)
        {
            var result = PathUtils.NormalizeJoin(basePath, child);
            result.Should().Be(expected);
        }

        [Fact]
        public void NormalizeJoin_DoesNotIntroduceLeadingDoubleSlash()
        {
            var result = PathUtils.NormalizeJoin("base", "///child");
            result.Should().Be("/base/child");
        }

        [Fact]
        public void SplitListing_TrimsAndSkipsEmptyLines()
        {
            var input = "\n ami-id \ninstance-id/\n \nlocal-hostname\r\n\n";
            var items = PathUtils.SplitListing(input).ToArray();

            items.Should().BeEquivalentTo(new[] { "ami-id", "instance-id/", "local-hostname" },
                opts => opts.WithStrictOrdering());
        }

        [Fact]
        public void SplitListing_WindowsNewlines_AreHandled()
        {
            var input = "a\r\nb/\r\nc\r\n";
            var items = PathUtils.SplitListing(input).ToArray();

            items.Should().BeEquivalentTo(new[] { "a", "b/", "c" }, opts => opts.WithStrictOrdering());
        }
    }
}