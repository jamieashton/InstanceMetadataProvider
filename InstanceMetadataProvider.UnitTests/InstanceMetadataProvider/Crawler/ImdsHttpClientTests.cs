using System.Net;
using System.Text;
using FluentAssertions;
using InstanceMetadataProvider.Crawler;
using InstanceMetadataProvider.Options;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace InstanceMetadata.Tests.InstanceMetadataProvider.Crawler;

public sealed class TestHttpMessageHandler : HttpMessageHandler
{
    public Func<HttpRequestMessage, HttpResponseMessage> Responder { get; set; } =
        _ => new HttpResponseMessage(HttpStatusCode.OK);

    public HttpRequestMessage? LastRequest { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        return Task.FromResult(Responder(request));
    }
}

public class ImdsHttpClientTests
{
    private static IOptions<ImdsOptions> Options(
        string baseUrl = "http://169.254.169.254",
        string root = "/latest",
        int timeoutSeconds = 30)
        => Microsoft.Extensions.Options.Options.Create(new ImdsOptions
        {
            ImdsBaseUrl = baseUrl,
            Root = root,
            Timeout = TimeSpan.FromSeconds(timeoutSeconds),
        });

    private static IHttpClientFactory FactoryReturning(TestHttpMessageHandler handler)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient().Returns(_ => new HttpClient(handler));
        return factory;
    }

    [Fact]
    public async Task InitializeAsync_WhenTokenEndpointSucceeds_StoresToken()
    {
        var handler = new TestHttpMessageHandler
        {
            Responder = req =>
            {
                // Token endpoint
                if (req.Method != HttpMethod.Put || !req.RequestUri!.AbsolutePath.EndsWith("/api/token"))
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
                    
                // Check TTL header is set to 21600
                req.Headers.TryGetValues("X-aws-ec2-metadata-token-ttl-seconds", out var ttlVals)
                    .Should().BeTrue();
                ttlVals!.Should().Contain("21600");

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("token-abc", Encoding.UTF8, "text/plain")
                };
            }
        };

        var httpFactory = FactoryReturning(handler);
        var sut = new ImdsHttpClient(httpFactory, Options());

        await sut.InitializeAsync();

        // After init, make a GET to ensure token header is attached
        handler.Responder = req =>
        {
            // Assert token header present on subsequent GET
            req.Headers.TryGetValues("X-aws-ec2-metadata-token", out var tokenVals).Should().BeTrue();
            tokenVals!.Should().Contain("token-abc");

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("ok")
            };
        };

        var result = await sut.GetStringAsync("/latest/meta-data/ami-id");

        // Assert
        result.Should().Be("ok");
    }

    [Fact]
    public async Task InitializeAsync_WhenTokenEndpointThrows_FallsBackToV1_NoTokenHeaderOnGet()
    {
        var handler = new TestHttpMessageHandler
        {
            Responder = req =>
            {
                if (req.Method == HttpMethod.Put && req.RequestUri!.AbsolutePath.EndsWith("/api/token"))
                {
                    // Simulate network/endpoint error
                    throw new HttpRequestException("boom");
                }

                // On GET, assert token header is NOT present
                req.Headers.Contains("X-aws-ec2-metadata-token").Should().BeFalse();

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("v1-ok")
                };
            }
        };

        var httpFactory = FactoryReturning(handler);
        var sut = new ImdsHttpClient(httpFactory, Options());

        await sut.InitializeAsync();
        var result = await sut.GetStringAsync("/latest/meta-data/iam/info");

        result.Should().Be("v1-ok");
    }

    [Fact]
    public async Task GetStringAsync_WithRelativePath_CombinesWithBaseUrl()
    {
        var handler = new TestHttpMessageHandler
        {
            Responder = req =>
            {
                req.Method.Should().Be(HttpMethod.Get);
                req.RequestUri!.ToString().Should().Be("http://169.254.169.254/latest/meta-data/hostname");
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("host")
                };
            }
        };
        var factory = FactoryReturning(handler);
        var sut = new ImdsHttpClient(factory, Options());

        var s = await sut.GetStringAsync("/latest/meta-data/hostname");

        s.Should().Be("host");
    }

    [Fact]
    public async Task GetStringAsync_WithAbsoluteUrl_UsesItAsIs()
    {
        var absolute = "http://example.com/custom/path";
        var handler = new TestHttpMessageHandler
        {
            Responder = req =>
            {
                req.Method.Should().Be(HttpMethod.Get);
                req.RequestUri!.ToString().Should().Be(absolute);
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("abs")
                };
            }
        };
        var factory = FactoryReturning(handler);
        var sut = new ImdsHttpClient(factory, Options());

        var s = await sut.GetStringAsync(absolute);

        s.Should().Be("abs");
    }

    [Fact]
    public async Task GetStringAsync_NonSuccessStatus_ReturnsNull()
    {
        var handler = new TestHttpMessageHandler
        {
            Responder = _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        };
        var factory = FactoryReturning(handler);
        var sut = new ImdsHttpClient(factory, Options());

        var s = await sut.GetStringAsync("/latest/meta-data/missing");

        s.Should().BeNull();
    }

    [Fact]
    public async Task GetStringAsync_Exception_ReturnsNull()
    {
        var handler = new TestHttpMessageHandler
        {
            Responder = _ => throw new HttpRequestException("network")
        };
        var factory = FactoryReturning(handler);
        var sut = new ImdsHttpClient(factory, Options());

        var s = await sut.GetStringAsync("/latest/meta-data/anything");

        s.Should().BeNull();
    }
}