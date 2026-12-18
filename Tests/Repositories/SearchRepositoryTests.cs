using FloodOnlineReportingTool.Database.Models.API;
using FloodOnlineReportingTool.Database.Options;
using FloodOnlineReportingTool.Database.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using NSubstitute;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Tests.Repositories;

public class SearchRepositoryTests
{
    [Fact]
    public async Task AddressSearch_UsesOSPlacesPostcodeEndpoint_WhenCustomUrlIsBlank()
    {
        HttpRequestMessage? request = null;
        var repository = CreateRepository(
            addressSearchUrl: "",
            responseFactory: message =>
            {
                request = message;
                return JsonResponse(OsPlacesResponse);
            });

        var addresses = await repository.AddressSearch("DT1 1AA", SearchAreaOptions.dorset, null, TestContext.Current.CancellationToken);

        Assert.NotNull(request);
        Assert.Equal("/search/places/v1/postcode", request!.RequestUri!.AbsolutePath);
        Assert.Contains("postcode=DT1%201AA", request.RequestUri.Query, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("test-key", request.Headers.GetValues("key").Single());
        var address = Assert.Single(addresses);
        Assert.Equal(1000123, address.UPRN);
        Assert.Equal("1 High Street, DORCHESTER, DT1 1AA", address.ConcatenatedAddress);
        Assert.Equal("DT1 1AA", address.Postcode);
        Assert.Equal(369000, address.Easting);
        Assert.Equal(90500, address.Northing);
    }

    [Fact]
    public async Task GetNearestPostcode_UsesOSPlacesNearestEndpoint_WhenCustomUrlIsBlank()
    {
        HttpRequestMessage? request = null;
        var repository = CreateRepository(
            nearestAddressesUrl: "",
            responseFactory: message =>
            {
                request = message;
                return JsonResponse(OsPlacesResponse);
            });

        var postcode = await repository.GetNearestPostcode(369000, 90500, SearchAreaOptions.uk, null, TestContext.Current.CancellationToken);

        Assert.NotNull(request);
        Assert.Equal("/search/places/v1/nearest", request.RequestUri!.AbsolutePath);
        Assert.Contains("point=369000,90500", request.RequestUri.Query, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("srs=EPSG:27700", request.RequestUri.Query, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("test-key", request.Headers.GetValues("key").Single());
        Assert.Equal("DT1 1AA", postcode);
    }

    [Fact]
    public async Task AddressSearch_ParsesDorsetResponse_WithDocumentedMapping()
    {
        using var settingsJson = new MemoryStream(Encoding.UTF8.GetBytes("""
            {
              "CustomAddressSearch": {
                "QueryParameters": { "query": "{postcode}", "searchArea": "{searchArea}" },
                "ApiKeyName": "X-API-Key",
                "ApiKeyLocation": "Header",
                "ResultsPointer": "",
                "Fields": {
                  "UPRN": "/UPRN", "ConcatenatedAddress": "/ConcatenatedAddress", "Postcode": "/Postcode",
                  "Easting": "/Easting", "Northing": "/Northing", "PrimaryClassification": "/PrimaryClassification",
                  "SecondaryClassification": "/SecondaryClassification"
                }
              }
            }
            """));
        var settings = new ConfigurationBuilder().AddJsonStream(settingsJson).Build()
            .GetSection("CustomAddressSearch").Get<CustomAddressEndpointOptions>();
        Assert.NotNull(settings);

        HttpRequestMessage? request = null;
        var repository = CreateRepository(
            addressSearchUrl: "https://custom.example/search",
            customAddressSearch: settings,
            responseFactory: message =>
            {
                request = message;
                return JsonResponse("""
                    [{"UPRN":1000123,"ConcatenatedAddress":"1 High Street","Street":"High Street","Postcode":"DT1 1AA",
                      "Easting":369000,"Northing":90500,"PrimaryClassification":"Residential","SecondaryClassification":"Detached"}]
                    """);
            });

        var addresses = await repository.AddressSearch("DT1 1AA", SearchAreaOptions.dorset, null, TestContext.Current.CancellationToken);

        Assert.NotNull(request);
        Assert.Equal("https://custom.example/search?query=DT1%201AA&searchArea=dorset", request!.RequestUri!.AbsoluteUri);
        Assert.Equal("test-key", request.Headers.GetValues("X-API-Key").Single());
        var address = Assert.Single(addresses);
        Assert.Equal(1000123, address.UPRN);
        Assert.Equal("Residential", address.PrimaryClassification);
        Assert.Equal("Detached", address.SecondaryClassification);
    }

    [Fact]
    public async Task AddressSearch_MapsNestedResultsAndEncodesParameters_WhenConfigured()
    {
        var settings = new CustomAddressEndpointOptions
        {
            QueryParameters = new() { ["q"] = "{postcode}", ["region"] = "{searchArea}" },
            ApiKeyName = "Subscription-Key",
            ApiKey = "search-only-key",
            ResultsPointer = "/results",
            Fields = new()
            {
                ["UPRN"] = "/id", ["ConcatenatedAddress"] = "/address/display~1label",
                ["Postcode"] = "/address/postcode", ["Easting"] = "/coords/0", ["Northing"] = "/coords/1",
                ["PrimaryClassification"] = "/class~0ification",
            },
        };
        var repository = CreateRepository(message =>
        {
            Assert.Equal("?format=json&q=DT1%201AA%26extra%3D1&region=dorset", message.RequestUri!.Query);
            Assert.Equal("search-only-key", Assert.Single(message.Headers.GetValues("Subscription-Key")));
            return JsonResponse("""
                {"results":[{"id":"1000123","address":{"display/label":"1 High Street","postcode":"DT1 1AA"},
                 "coords":[369000.25,"90500.5"],"class~ification":"Residential"}]}
                """);
        }, addressSearchUrl: "https://custom.example/search?format=json", customAddressSearch: settings);

        var address = Assert.Single(await repository.AddressSearch("DT1 1AA&extra=1", SearchAreaOptions.dorset, null, TestContext.Current.CancellationToken));
        Assert.Equal(new ApiAddress
        {
            UPRN = 1000123, ConcatenatedAddress = "1 High Street", Postcode = "DT1 1AA",
            Easting = 369000.25, Northing = 90500.5, PrimaryClassification = "Residential",
        }, address);
    }

    [Theory]
    [InlineData("""[{"Postcode":"DT1 1AA"},{"Postcode":"DT2 2AA"}]""", "DT1 1AA")]
    [InlineData("[]", null)]
    public async Task GetNearestPostcode_UsesQueryKeyAndMapsOnlyPostcode_FromRootArray(string payload, string? expected)
    {
        var settings = new CustomAddressEndpointOptions
        {
            QueryParameters = new() { ["point"] = "{easting},{northing}", ["limit"] = "1" },
            ApiKeyLocation = "Query",
            ApiKeyName = "token",
            ApiKey = "key + &",
            ResultsPointer = "",
            Fields = new() { ["Postcode"] = "/Postcode" },
        };
        var repository = CreateRepository(message =>
        {
            Assert.Equal("?point=369000.25%2C90500.5&limit=1&token=key%20%2B%20%26", message.RequestUri!.Query);
            Assert.False(message.Headers.Contains("X-API-Key"));
            return JsonResponse(payload);
        }, nearestAddressesUrl: "https://custom.example/nearest", customNearestAddresses: settings);

        Assert.Equal(expected, await repository.GetNearestPostcode(369000.25, 90500.5, SearchAreaOptions.uk, null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AddressSearch_ReportsMappingError_WhenRequiredFieldIsMissing()
    {
        var settings = new CustomAddressEndpointOptions
        {
            ApiKeyName = "X-API-Key",
            Fields = new()
            {
                ["UPRN"] = "/UPRN", ["ConcatenatedAddress"] = "/ConcatenatedAddress", ["Postcode"] = "/Postcode",
                ["Easting"] = "/Easting", ["Northing"] = "/Northing",
            },
        };
        var repository = CreateRepository(message =>
        {
            Assert.Equal("https://custom.example/search", message.RequestUri!.AbsoluteUri);
            return JsonResponse("""
                [{"UPRN":1000123,"ConcatenatedAddress":"1 High Street","Postcode":"DT1 1AA","Easting":369000}]
                """);
        }, addressSearchUrl: "https://custom.example/search", customAddressSearch: settings);

        var error = await Assert.ThrowsAsync<JsonException>(() => repository.AddressSearch("DT1 1AA", SearchAreaOptions.dorset, null, TestContext.Current.CancellationToken));
        Assert.Contains("Northing", error.Message, StringComparison.Ordinal);
    }

    private static SearchRepository CreateRepository(
        Func<HttpRequestMessage, HttpResponseMessage> responseFactory,
        string? addressSearchUrl = null,
        string? nearestAddressesUrl = null,
        CustomAddressEndpointOptions? customAddressSearch = null,
        CustomAddressEndpointOptions? customNearestAddresses = null)
    {
        var handler = new CallbackHttpMessageHandler(responseFactory);
        var httpClientFactory = Substitute.For<IHttpClientFactory>();
        httpClientFactory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(handler));

        var options = Options.Create(new FortPublicOptions
        {
            PathBase = "report-flooding",
            BaseUrl = new Uri("https://example.test/"),
            Addressing = new AddressingOptions
            {
                ApiKey = "test-key",
                AddressSearchUrl = addressSearchUrl,
                NearestAddressesUrl = nearestAddressesUrl,
                CustomAddressSearch = customAddressSearch ?? new(),
                CustomNearestAddresses = customNearestAddresses ?? new(),
            },
            AccessTokenIssueDurationMonths = 6,
            OSApiKey = "map-key",
            DataRetentionYears = 7,
            WebStatisticsProviderName = "Test",
            WebStatisticsProviderUrl = new Uri("https://example.test/"),
        });

        return new SearchRepository(httpClientFactory, options);
    }

    private static HttpResponseMessage JsonResponse(string json)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
    }

    private const string OsPlacesResponse = """
        {
          "results": [
            {
              "DPA": {
                "UPRN": "1000123",
                "ADDRESS": "1 High Street, DORCHESTER, DT1 1AA",
                "BUILDING_NUMBER": "1",
                "THOROUGHFARE_NAME": "High Street",
                "POST_TOWN": "DORCHESTER",
                "POSTCODE": "DT1 1AA",
                "X_COORDINATE": 369000,
                "Y_COORDINATE": 90500,
                "LNG": -2.44,
                "LAT": 50.71
              }
            }
          ]
        }
        """;

    private sealed class CallbackHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(responseFactory(request));
        }
    }
}
