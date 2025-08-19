using InstanceMetadataProvider.Interfaces;
using InstanceMetadataProvider.Options;

namespace InstanceMetadataProvider.Crawler;

internal sealed class ImdsHttpClient : IImdsHttp
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly ImdsOptions _options;
    private string? _token;

    private const string HeaderMetadataTokenTtl = "X-aws-ec2-metadata-token-ttl-seconds";
    private const string HeaderMetadataToken = "X-aws-ec2-metadata-token";

    public ImdsHttpClient(IHttpClientFactory httpFactory, Microsoft.Extensions.Options.IOptions<ImdsOptions> opts)
    {
        _httpFactory = httpFactory;
        _options = opts.Value;
    }

    public async Task InitializeAsync()
    {
        //Attempt to fetch token for IMDSv2 otherwise fallback to v1
        try
        {
            using var http = CreateClient();
            using var req = new HttpRequestMessage(HttpMethod.Put, $"{_options.ImdsBaseUrl}{_options.Root}/api/token");
            req.Headers.TryAddWithoutValidation(HeaderMetadataTokenTtl, "21600");
            var resp = await http.SendAsync(req);
            if (resp.IsSuccessStatusCode)
            {
                _token = await resp.Content.ReadAsStringAsync();
            }
        }
        catch
        {
            _token = null; // fallback to IMDSv1
        }
    }

    public async Task<string?> GetStringAsync(string pathOrAbsoluteUrl)
    {
        var url = pathOrAbsoluteUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
            ? pathOrAbsoluteUrl
            : _options.ImdsBaseUrl.TrimEnd('/') + pathOrAbsoluteUrl;

        try
        {
            using var http = CreateClient();
            if (!string.IsNullOrEmpty(_token))
            {
                http.DefaultRequestHeaders.Remove(HeaderMetadataToken);
                http.DefaultRequestHeaders.Add(HeaderMetadataToken, _token);
            }

            var resp = await http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadAsStringAsync();
        }
        catch
        {
            return null;
        }
    }

    private HttpClient CreateClient()
    {
        var http = _httpFactory.CreateClient();
        http.Timeout = _options.Timeout;
        return http;
    }
}