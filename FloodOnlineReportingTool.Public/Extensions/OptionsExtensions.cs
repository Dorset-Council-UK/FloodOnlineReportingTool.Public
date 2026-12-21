using FloodOnlineReportingTool.Database.Options;

#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Microsoft.AspNetCore.Builder;
#pragma warning restore IDE0130 // Namespace does not match folder structure

internal static class OptionsExtensions
{
    public static GISOptions AddGISOptions(this IHostApplicationBuilder builder)
    {
        var section = builder.Configuration.GetRequiredSection(GISOptions.SectionName);

        // Ensure that the BaseUrl ends with a single slash
        string? configuredBaseUrl = section.GetValue<string>("BaseUrl");
        string baseUrl = string.IsNullOrWhiteSpace(configuredBaseUrl)
            ? string.Empty
            : $"{configuredBaseUrl.Trim().TrimEnd('/')}/";

        // Remove all / and \ characters from the start and end of the path base option
        string? pathBase = section.GetValue<string>("PathBase")?.Trim().Trim('/', '\\') ?? null;

        // create a URI with the base and path
        string url = string.IsNullOrWhiteSpace(pathBase) ? baseUrl : $"{baseUrl}{pathBase}/";
        Uri uri = Uri.TryCreate(url, UriKind.Absolute, out Uri? result) ? result : new Uri(string.Empty, UriKind.Relative);

        GISOptions gisOptions = new()
        {
            ApiKey = section.GetValue<string>("ApiKey") ?? string.Empty,
            PathBase = pathBase,
            BaseUrl = uri,
            AddressSearchUrl = section.GetValue<Uri>("AddressSearchUrl") ?? new Uri(string.Empty, UriKind.Relative),
            NearestAddressesUrl = section.GetValue<Uri>("NearestAddressesUrl") ?? new Uri(string.Empty, UriKind.Relative),
            AccessTokenIssueDurationMonths = section.GetValue<int?>("AccessTokenIssueDurationMonths") ?? 6,
            OSApiKey = section.GetValue<string>("OSApiKey") ?? string.Empty,
            OSLicenceNumber = section.GetValue<string>("OSLicenceNumber"),
            DataRetentionYears = section.GetValue<int?>("DataRetentionYears") ?? 7,
            WebStatisticsProviderName = section.GetValue<string>("WebStatisticsProviderName") ?? "Microsoft Application Insights",
            WebStatisticsProviderUrl = section.GetValue<Uri>("WebStatisticsProviderUrl") ?? new Uri("https://azure.microsoft.com/en-us/products/monitor"),
        };

        builder.Services.AddOptions<GISOptions>()
            .Configure(options => options = gisOptions)
            .Validate(options => !string.IsNullOrWhiteSpace(options.ApiKey), $"'{section.Key}:ApiKey' is required.")
            .Validate(options => options.BaseUrl is not null, $"'{section.Key}:BaseUrl' is required.")
            .Validate(options => options.BaseUrl is { IsAbsoluteUri: true } uri &&
                uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
                uri.PathAndQuery.Equals("/", StringComparison.OrdinalIgnoreCase) && uri.Fragment == "",
                failureMessage: $"'{section.Key}:BaseUrl' must be an absolute HTTPS URL.")
            .Validate(options => options.AddressSearchUrl is { IsAbsoluteUri: true } uri && uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase),
                failureMessage: $"'{section.Key}:AddressSearchUrl' must be an absolute HTTPS URL.")
            .Validate(options => options.NearestAddressesUrl is { IsAbsoluteUri: true } uri && uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase),
                failureMessage: $"'{section.Key}:NearestAddressesUrl' must be an absolute HTTPS URL.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.OSApiKey), $"'{section.Key}:OSApiKey' is required.")
            .ValidateOnStart();

        return gisOptions;
    }

    public static T? AddOptions_Optional<T>(
        this IHostApplicationBuilder builder, 
        string sectionName
    ) 
        where T : class 
    {
        var section = builder.Configuration.GetSection(sectionName);
        builder.Services.Configure<T>(section);
        return section.Get<T>();
    }

    public static T AddOptions_Required<T>(
        this IHostApplicationBuilder builder,
        string sectionName
    )
        where T : class
    {
        var section = builder.Configuration.GetRequiredSection(sectionName);
        builder.Services.Configure<T>(section);
        var options = section.Get<T>()
            ?? throw new InvalidOperationException($"Configuration section '{sectionName}' is not properly defined.");
        return options;
    }
}
