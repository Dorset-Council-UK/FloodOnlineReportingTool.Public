using FloodOnlineReportingTool.Database.Exceptions;
using FloodOnlineReportingTool.Database.Models.API;
using FloodOnlineReportingTool.Database.Options;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace FloodOnlineReportingTool.Database.Repositories;

public partial class SearchRepository : ISearchRepository
{
    public const string CustomClientName = "CustomAddressApi";

    private static readonly Uri OsPlacesBaseUri = new("https://api.os.uk/search/places/v1/");

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AddressingOptions _options;
    private readonly JsonSerializerOptions _jsonOptions;

    public SearchRepository(IHttpClientFactory httpClientFactory, IOptions<FortPublicOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value.Addressing;

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
        };
    }

    private Task<HttpResponseMessage> SendAddressSearch(Uri? customUri, string postcode, SearchAreaOptions searchArea, Uri? referer, CancellationToken ct)
    {
        if (customUri is null)
        {
            var uri = new UriBuilder(new Uri(OsPlacesBaseUri, "postcode"))
            {
                Query = $"postcode={Uri.EscapeDataString(postcode)}&dataset=DPA&maxresults=100&output_srs=EPSG:27700",
            }.Uri;
            return GetResponse(uri, referer, "key", GetApiKey(), isCustom: false, ct);
        }

        return SendCustomRequest(customUri, _options.CustomAddressSearch,
            new Dictionary<string, string>(StringComparer.Ordinal) { ["postcode"] = postcode, ["searchArea"] = searchArea.ToString() },
            referer, ct);
    }

    private Task<HttpResponseMessage> SendNearestSearch(Uri? customUri, double easting, double northing, SearchAreaOptions searchArea, Uri? referer, CancellationToken ct)
    {
        if (customUri is null)
        {
            var uri = new UriBuilder(new Uri(OsPlacesBaseUri, "nearest"))
            {
                Query = string.Create(CultureInfo.InvariantCulture, $"point={easting},{northing}&srs=EPSG:27700&output_srs=EPSG:27700&radius=1000"),
            }.Uri;
            return GetResponse(uri, referer, "key", GetApiKey(), isCustom: false, ct);
        }

        return SendCustomRequest(customUri, _options.CustomNearestAddresses,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["easting"] = easting.ToString(CultureInfo.InvariantCulture),
                ["northing"] = northing.ToString(CultureInfo.InvariantCulture),
                ["searchArea"] = searchArea.ToString(),
            },
            referer, ct);
    }

    private Task<HttpResponseMessage> SendCustomRequest(Uri endpoint, CustomAddressEndpointOptions options,
        Dictionary<string, string> tokens, Uri? referer, CancellationToken ct)
    {
        var key = GetApiKey(options);
        var keyName = options.ApiKeyName;
        if (string.IsNullOrWhiteSpace(keyName))
        {
            throw new ConfigurationMissingException("Set ApiKeyName in the custom address operation's settings.");
        }

        var keyLocation = string.IsNullOrWhiteSpace(options.ApiKeyLocation) ? "Header" : options.ApiKeyLocation;
        var query = new List<string>();
        if (endpoint.Query.Length > 1)
        {
            query.Add(endpoint.Query[1..]);
        }

        foreach (var (name, template) in options.QueryParameters)
        {
            var value = QueryPlaceholder().Replace(template, match => tokens.TryGetValue(match.Groups[1].Value, out var replacement)
                ? replacement
                : throw new ConfigurationMissingException("A custom address query parameter uses an unsupported placeholder."));
            query.Add(EncodeParameter(name, value));
        }

        if (string.Equals(keyLocation, "Query", StringComparison.OrdinalIgnoreCase))
        {
            if (endpoint.Scheme != Uri.UriSchemeHttps)
            {
                throw new ConfigurationMissingException("Custom address endpoints must use HTTPS when the API key is in the query string.");
            }

            var queryNames = string.Join('&', query).Split('&').Select(parameter => Uri.UnescapeDataString(parameter.Split('=', 2)[0].Replace('+', ' ')));
            if (queryNames.Contains(keyName, StringComparer.OrdinalIgnoreCase))
            {
                throw new ConfigurationMissingException("The custom address API key name duplicates an existing query parameter.");
            }

            query.Add(EncodeParameter(keyName, key));
            return GetResponse(new UriBuilder(endpoint) { Query = string.Join('&', query) }.Uri, referer, null, key, isCustom: true, ct);
        }

        if (!string.Equals(keyLocation, "Header", StringComparison.OrdinalIgnoreCase)
            || !keyName.All(c => char.IsAsciiLetterOrDigit(c) || "!#$%&'*+-.^_`|~".Contains(c)))
        {
            throw new ConfigurationMissingException("Set the custom address ApiKeyLocation to Header or Query and provide a valid ApiKeyName.");
        }

        return GetResponse(new UriBuilder(endpoint) { Query = string.Join('&', query) }.Uri, referer, keyName, key, isCustom: true, ct);
    }

    private static string EncodeParameter(string name, string value) => $"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(value)}";

    [GeneratedRegex(@"\{([^{}]*)\}|[{}]")]
    private static partial Regex QueryPlaceholder();

    private static Uri? GetConfiguredUri(string? configuredUrl, string settingName)
    {
        if (string.IsNullOrWhiteSpace(configuredUrl))
        {
            return null;
        }

        if (Uri.TryCreate(configuredUrl, UriKind.Absolute, out var uri)
            && uri.Scheme is "http" or "https" && uri.UserInfo.Length == 0 && uri.Fragment.Length == 0)
        {
            return uri;
        }

        throw new ConfigurationMissingException($"The configured URL in FortPublic > Addressing > {settingName} must be an absolute HTTP(S) URL without user info or a fragment.");
    }

    private string GetApiKey(CustomAddressEndpointOptions? options = null)
    {
        var key = string.IsNullOrWhiteSpace(options?.ApiKey) ? _options.ApiKey : options.ApiKey;
        if (string.IsNullOrWhiteSpace(key) || key.Contains('\r') || key.Contains('\n'))
        {
            throw new ConfigurationMissingException("Set a valid API key under FortPublic:Addressing or in the custom operation's settings.");
        }

        return key;
    }

    private async Task<HttpResponseMessage> GetResponse(Uri uri, Uri? referer, string? keyHeader, string key, bool isCustom, CancellationToken ct)
    {
        using var client = isCustom ? _httpClientFactory.CreateClient(CustomClientName) : _httpClientFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.UserAgent.ParseAdd("HttpClientFactory-FortApplication");
        request.Headers.Referrer = referer;
        if (keyHeader is not null && !request.Headers.TryAddWithoutValidation(keyHeader, key))
        {
            throw new ConfigurationMissingException("The configured address API key name is not a request header.");
        }

        return await client.SendAsync(request, ct);
    }

    private async Task<IList<ApiAddress>> ReadOsPlacesAddresses(HttpResponseMessage response, CancellationToken ct)
    {
        var osPlacesResponse = await response.Content.ReadFromJsonAsync<OsPlacesResponse>(_jsonOptions, ct);
        return osPlacesResponse?.Results?
            .Select(result => result.DPA)
            .OfType<OsPlacesAddress>()
            .Select(MapOsPlacesAddress)
            .ToList() ?? [];
    }

    private static ApiAddress MapOsPlacesAddress(OsPlacesAddress address)
    {
        if (!long.TryParse(address.UPRN, NumberStyles.None, CultureInfo.InvariantCulture, out var uprn))
        {
            throw new JsonException("An OS Places result did not contain a valid UPRN.");
        }

        return new ApiAddress
        {
            UPRN = uprn,
            ConcatenatedAddress = address.ADDRESS ?? throw new JsonException("An OS Places result did not contain an address."),
            Postcode = address.POSTCODE ?? throw new JsonException("An OS Places result did not contain a postcode."),
            PrimaryClassification = string.IsNullOrWhiteSpace(address.CLASSIFICATION_CODE) ? "Unknown" : address.CLASSIFICATION_CODE.StartsWith("R", StringComparison.OrdinalIgnoreCase) ? "Residential" : "Commercial",
            SecondaryClassification = address.CLASSIFICATION_CODE_DESCRIPTION,
            Easting = address.X_COORDINATE ?? 0,
            Northing = address.Y_COORDINATE ?? 0,
        };
    }

    private static void EnsureAvailable(HttpResponseMessage response, string serviceName)
    {
        if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.BadRequest)
        {
            throw new HttpRequestException($"{serviceName} is not available. Status code: {response.StatusCode}", null, response.StatusCode);
        }
    }

    public async Task<IList<ApiAddress>> AddressSearch(string postcode, SearchAreaOptions searchArea, Uri? referer, CancellationToken ct)
    {
        var customUri = GetConfiguredUri(_options.AddressSearchUrl, nameof(_options.AddressSearchUrl));
        using var response = await SendAddressSearch(customUri, postcode, searchArea, referer, ct);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        if (customUri is null)
        {
            return await ReadOsPlacesAddresses(response, ct);
        }

        return await CustomAddressResponse.ReadAddresses(response.Content, _options.CustomAddressSearch, ct);
    }

    public async Task<string?> GetNearestPostcode(double easting, double northing, SearchAreaOptions searchArea, Uri? referer, CancellationToken ct)
    {
        var customUri = GetConfiguredUri(_options.NearestAddressesUrl, nameof(_options.NearestAddressesUrl));
        using var response = await SendNearestSearch(customUri, easting, northing, searchArea, referer, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        if (customUri is null)
        {
            return (await ReadOsPlacesAddresses(response, ct)).FirstOrDefault()?.Postcode;
        }

        return await CustomAddressResponse.ReadNearestPostcode(response.Content, _options.CustomNearestAddresses, ct);
    }

    public async Task IsAddressSearchAvailable(Uri? referer, SearchAreaOptions searchArea, CancellationToken ct)
    {
        var customUri = GetConfiguredUri(_options.AddressSearchUrl, nameof(_options.AddressSearchUrl));
        using var response = await SendAddressSearch(customUri, "", searchArea, referer, ct);
        EnsureAvailable(response, "Address search");
    }

    public async Task IsNearestAddressAvailable(Uri? referer, SearchAreaOptions searchArea, CancellationToken ct)
    {
        var customUri = GetConfiguredUri(_options.NearestAddressesUrl, nameof(_options.NearestAddressesUrl));
        using var response = await SendNearestSearch(customUri, 0, 0, searchArea, referer, ct);
        EnsureAvailable(response, "Nearest address search");
    }

    private sealed record OsPlacesResponse
    {
        [JsonPropertyName("results")]
        public List<OsPlacesResult>? Results { get; init; }
    }

    private sealed record OsPlacesResult
    {
        [JsonPropertyName("DPA")]
        public OsPlacesAddress? DPA { get; init; }
    }
}
