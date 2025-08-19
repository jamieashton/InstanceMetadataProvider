using InstanceMetadataProvider.Crawler;
using InstanceMetadataProvider.Interfaces;
using InstanceMetadataProvider.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace InstanceMetadataProvider.DependencyInjection;

/// <summary>
/// DI helpers to register the Instance Metadata crawler and its dependencies.
/// </summary>
public static class ServicesExtensions
{
    /// <summary>
    /// Registers the Instance Metadata Provider with default <see cref="ImdsOptions"/>.
    /// You can override options later via <see cref="IOptions{TOptions}"/> or by calling the overloads.
    /// </summary>
    public static IServiceCollection AddInstanceMetadataProvider(this IServiceCollection services)
    {
        // Basic HttpClient (IHttpClientFactory)
        services.AddHttpClient();

        // Options (leave defaults unless configured elsewhere)
        services.AddOptions<ImdsOptions>();

        // Core plumbing (use TryAdd to allow app overrides)
        services.AddSingleton<IImdsHttp, ImdsHttpClient>();
        services.AddSingleton<INodeParser, NodeParser>();
        services.AddSingleton<IImdsCrawler, ImdsCrawler>();
        services.AddSingleton<IInstanceMetadataProvider, CrawlerMetadataProvider>();

        return services;
    }

    /// <summary>
    /// Registers the provider and allows programmatic configuration of <see cref="ImdsOptions"/>.
    /// </summary>
    public static IServiceCollection AddInstanceMetadataProvider(
        this IServiceCollection services,
        Action<ImdsOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        services.AddInstanceMetadataProvider(); // base registrations
        services.PostConfigure(configure);      // apply caller's config after any defaults

        return services;
    }

    /// <summary>
    /// Registers the provider and binds <see cref="ImdsOptions"/> from an <see cref="IConfiguration"/> section.
    /// </summary>
    /// <param name="section">Configuration section containing ImdsOptions keys (ImdsBaseUrl, Root, Timeout).</param>
    public static IServiceCollection AddInstanceMetadataProvider(
        this IServiceCollection services,
        IConfiguration section)
    {
        ArgumentNullException.ThrowIfNull(section);

        services.AddInstanceMetadataProvider();    // base registrations
        services.Configure<ImdsOptions>(section);  // bind options

        return services;
    }
}