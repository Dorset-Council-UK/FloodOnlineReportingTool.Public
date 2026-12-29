using FloodOnlineReportingTool.Contracts.Shared;
using Messaging.Options;

namespace Microsoft.Extensions.Hosting;

internal static class MessagingExtensions
{
    extension(IHostApplicationBuilder builder)
    {
        internal IHostApplicationBuilder AddMessagingOptions()
        {
            builder.Services.AddOptions<MessagingOptions>()
                .Configure(options =>
                {
                    // Ensure that the BaseUrl ends with a single slash
                    string? configuredBaseUrl = builder.Configuration["BaseUrl"];
                    string baseUrl = string.IsNullOrWhiteSpace(configuredBaseUrl)
                        ? string.Empty
                        : $"{configuredBaseUrl.Trim().TrimEnd('/')}/";

                    // Remove all / and \ characters from the start and end of the path base option
                    string? pathBase = builder.Configuration["PathBase"]?.Trim().Trim('/', '\\') ?? null;

                    // create a URI with the base and path
                    string url = string.IsNullOrWhiteSpace(pathBase) ? baseUrl : $"{baseUrl}{pathBase}/";
                    Uri uri = Uri.TryCreate(url, UriKind.Absolute, out Uri? result) ? result : new Uri(string.Empty, UriKind.Relative);

                    options.TopicSuffix = builder.Configuration["Messaging:TopicSuffix"]?.Trim();
                    options.SubscriptionName = builder.Configuration["Inbox:SubscriptionName"] ?? string.Empty;
                    options.PathBase = pathBase;
                    options.BaseUrl = uri;
                })
                .Validate(options => !string.IsNullOrWhiteSpace(options.SubscriptionName), "'Inbox:SubscriptionName' is required.")
                .Validate(options => options.BaseUrl is { IsAbsoluteUri: true } uri &&
                    (uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) || uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)),
                    failureMessage: "'BaseUrl' must be an absolute HTTP or HTTPS URL.")
                .ValidateOnStart();

            return builder;
        }

        internal IHostApplicationBuilder AddPublicOptions()
        {
            builder.Services.AddOptions<PublicOptions>()
                .Configure(options =>
                {
                    var section = builder.Configuration.GetRequiredSection(PublicOptions.SectionName);
                    section.Bind(options);
                })
                .Validate(options => Enum.IsDefined(typeof(Customer), options.Customer), "'Public:Customer' must be a valid Customer enum value.")
                .ValidateOnStart();
            return builder;
        }
    }
}
