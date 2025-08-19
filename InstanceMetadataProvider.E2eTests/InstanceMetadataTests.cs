using System.Text.Json.Nodes;
using FluentAssertions;
using InstanceMetadataProvider.Crawler;
using InstanceMetadataProvider.DependencyInjection;
using InstanceMetadataProvider.Interfaces;
using InstanceMetadataProvider.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InstanceMetadata.E2e;

public class InstanceMetadataTests : IAsyncLifetime
{
    private static readonly string DefaultEndpoint = "http://localhost:1338";
    private string _endpoint = DefaultEndpoint;

    // Run once before any tests in this class: verify the container is reachable.
    public async Task InitializeAsync()
    {
        _endpoint = Environment.GetEnvironmentVariable("AWS_EC2_METADATA_SERVICE_ENDPOINT")
                    ?? DefaultEndpoint;

        await EnsureImdsAvailableAsync(_endpoint);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task EnsureImdsAvailableAsync(string endpoint)
    {
        using var http = new HttpClient();
        http.Timeout = TimeSpan.FromSeconds(2);
        var url = endpoint.TrimEnd('/') + "/latest/meta-data/";

        // Small retry loop to cover container cold start
        var attempts = 0;
        Exception? last = null;

        //single attempt to fail fast
        try
        {
            var resp = await http.GetAsync(url);
            if (resp.IsSuccessStatusCode) return;

            last = new InvalidOperationException(
                $"IMDS mock at {endpoint} responded with {resp.StatusCode}");
        }
        catch (Exception ex)
        {
            last = ex;
        }


        throw new InvalidOperationException(
            $"IMDS mock at {Safe(endpoint)} is not reachable after retries. " +
            $"Ensure the amazon-ec2-metadata-mock container is running and mapped correctly.", last);

        static string Safe(string s) => s ?? "<null>";
    }

    private IHost BuildHost()
    {
        var builder = Host.CreateApplicationBuilder();

        builder.Services.AddHttpClient();
        
        builder.Services.AddInstanceMetadataProvider(options =>
        {
            options.ImdsBaseUrl = Environment.GetEnvironmentVariable("AWS_EC2_METADATA_SERVICE_ENDPOINT") ?? "http://localhost:1338";
            options.Root = "/latest";
            options.Timeout = TimeSpan.FromSeconds(2);
        });

        return builder.Build();
    }

    [Fact]
    public async Task GetAllAsync_builds_tree_and_contains_common_keys()
    {
        using var host = BuildHost();
        var provider = host.Services.GetRequiredService<IInstanceMetadataProvider>();

        var all = await provider.GetAllAsync();

        all.Should().NotBeNull();
        all.ContainsKey("meta-data").Should().BeTrue("root object should contain IMDS meta-data");

        var meta = all["meta-data"].Should().BeOfType<JsonObject>().Subject;

        meta.ContainsKey("ami-id").Should().BeTrue("AMI ID is a standard IMDS key");
        meta.ContainsKey("hostname").Should().BeTrue("hostname is a standard IMDS key");
        meta.ContainsKey("placement").Should().BeTrue("placement/ is a directory in IMDS");

        var placement = meta["placement"].Should().BeOfType<JsonObject>().Subject;
        placement.ContainsKey("availability-zone").Should().BeTrue();
        placement["availability-zone"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task GetAsync_reads_known_leaf_values()
    {
        using var host = BuildHost();
        var provider = host.Services.GetRequiredService<IInstanceMetadataProvider>();

        var amiNode = await provider.GetAsync("ami-id");
        amiNode.Should().NotBeNull();
        amiNode!.GetValue<string>().Should().MatchRegex(@"^ami-[a-zA-Z0-9]+$");

        var azNode = await provider.GetAsync("placement/availability-zone");
        azNode.Should().NotBeNull();
        azNode!.GetValue<string>().Should().MatchRegex(@"^[a-z]{2}-[a-z]+-\d+[a-z]$"); // e.g., eu-west-1a
    }

    [Fact]
    public async Task GetAsync_returns_null_for_missing_path()
    {
        using var host = BuildHost();
        var provider = host.Services.GetRequiredService<IInstanceMetadataProvider>();

        var missing = await provider.GetAsync("this/does/not/exist");
        missing.Should().BeNull();
    }
}