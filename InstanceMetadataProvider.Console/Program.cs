using InstanceMetadataProvider.DependencyInjection;
using InstanceMetadataProvider.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddInstanceMetadataProvider(options =>
{
    options.ImdsBaseUrl = Environment.GetEnvironmentVariable("AWS_EC2_METADATA_SERVICE_ENDPOINT") ?? "http://169.254.169.254";
    options.Root = "/latest";
    options.Timeout = TimeSpan.FromSeconds(2);
});

var host = builder.Build();
var provider = host.Services.GetRequiredService<IInstanceMetadataProvider>();

var fullMetadata = await provider.GetAllAsync();
Console.WriteLine(fullMetadata);

var specificPath = await provider.GetAsync("ami-id");
Console.WriteLine(specificPath);