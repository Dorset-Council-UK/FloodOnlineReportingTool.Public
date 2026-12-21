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
                    Uri uri = Uri.TryCreate(baseUrl, UriKind.Absolute, out Uri? result) ? result : new Uri(string.Empty, UriKind.Relative);

                    // Remove all / and \ characters from the start and end of the path base option
                    string? configuredPathBase = builder.Configuration["PathBase"];
                    string? pathBase = string.IsNullOrWhiteSpace(configuredPathBase)
                        ? null
                        : configuredPathBase.Trim().Trim('/', '\\');

                    options.TopicSuffix = builder.Configuration["Messaging:TopicSuffix"];
                    options.SubscriptionName = builder.Configuration["Inbox:SubscriptionName"] ?? string.Empty;
                    options.PathBase = pathBase;
                    options.BaseUrl = uri;
                })
                .Validate(options => !string.IsNullOrWhiteSpace(options.SubscriptionName), "'Inbox:SubscriptionName' is required.")
                .Validate(options => options.BaseUrl is not null, "'BaseUrl' is required.")
                .Validate(options => options.BaseUrl is { IsAbsoluteUri: true } uri &&
                    (uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) || uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)),
                    failureMessage: "'BaseUrl' must be an absolute HTTP or HTTPS URL.")
                .ValidateOnStart();

            return builder;
        }
    }
}
