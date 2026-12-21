using FloodOnlineReportingTool.Database.Options;

#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Microsoft.AspNetCore.Builder;
#pragma warning restore IDE0130 // Namespace does not match folder structure

internal static class OptionsExtensions
{
    public static GISOptions AddGISOptions(this IHostApplicationBuilder builder)
    {
        var section = builder.Configuration.GetRequiredSection(GISOptions.SectionName);

        builder.Services.AddOptions<GISOptions>()
            .Configure(options =>
            {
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

                options.ApiKey = section.GetValue<string>("ApiKey") ?? string.Empty;
                options.PathBase = pathBase;
                options.BaseUrl = uri;
                options.AddressSearchUrl = section.GetValue<Uri>("AddressSearchUrl") ?? new Uri(string.Empty, UriKind.Relative);
                options.NearestAddressesUrl = section.GetValue<Uri>("NearestAddressesUrl") ?? new Uri(string.Empty, UriKind.Relative);
                options.AccessTokenIssueDurationMonths = section.GetValue<int?>("AccessTokenIssueDurationMonths") ?? 6;
                options.OSApiKey = section.GetValue<string>("OSApiKey") ?? string.Empty;
                options.OSLicenceNumber = section.GetValue<string>("OSLicenceNumber");
                options.DataRetentionYears = section.GetValue<int?>("DataRetentionYears") ?? 7;
                options.WebStatisticsProviderName = section.GetValue<string>("WebStatisticsProviderName") ?? "Microsoft Application Insights";
                options.WebStatisticsProviderUrl = section.GetValue<Uri>("WebStatisticsProviderUrl") ?? new Uri("https://azure.microsoft.com/en-us/products/monitor");
            })
            .Validate(options => !string.IsNullOrWhiteSpace(options.ApiKey), $"'{section.Key}:ApiKey' is required.")
            .Validate(options => options.BaseUrl is { IsAbsoluteUri: true } uri &&
                uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(uri.Query) &&
                string.IsNullOrWhiteSpace(uri.Fragment),
                failureMessage: $"'{section.Key}:BaseUrl' must be an absolute HTTPS URL.")
            .Validate(options => options.AddressSearchUrl is { IsAbsoluteUri: true } uri && uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase),
                failureMessage: $"'{section.Key}:AddressSearchUrl' must be an absolute HTTPS URL.")
            .Validate(options => options.NearestAddressesUrl is { IsAbsoluteUri: true } uri && uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase),
                failureMessage: $"'{section.Key}:NearestAddressesUrl' must be an absolute HTTPS URL.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.OSApiKey), $"'{section.Key}:OSApiKey' is required.")
            .ValidateOnStart();

        var options = section.Get<GISOptions>()
            ?? throw new InvalidOperationException($"Configuration section '{section.Key}' is not properly defined.");

        return options;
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
