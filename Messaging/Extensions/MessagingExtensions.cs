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
                    string? configuredPathBase = builder.Configuration["PathBase"];
                    string? pathBase = string.IsNullOrWhiteSpace(configuredPathBase)
                        ? null
                        : configuredPathBase.Trim().Trim('/', '\\');

                    // Calculate the PublicApplicationUri from BaseUrl and PathBase
                    string url = string.IsNullOrWhiteSpace(pathBase) ? baseUrl : $"{baseUrl}{pathBase}/";
                    Uri uri = Uri.TryCreate(url, UriKind.Absolute, out Uri? result) ? result : new Uri(string.Empty, UriKind.Relative);

                    options.TopicSuffix = builder.Configuration["Messaging:TopicSuffix"];
                    options.SubscriptionName = builder.Configuration["Inbox:SubscriptionName"] ?? string.Empty;
                    options.PathBase = pathBase;
                    options.BaseUrl = baseUrl;
                    options.PublicApplicationUri = uri;
                })
                .Validate(options => !string.IsNullOrWhiteSpace(options.SubscriptionName), "'Inbox:SubscriptionName' is required.")
                .Validate(options => !string.IsNullOrWhiteSpace(options.BaseUrl), "'BaseUrl' is required.")
                .Validate(options => options.PublicApplicationUri is { IsAbsoluteUri: true } uri &&
                    (uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) || uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)),
                    failureMessage: "'BaseUrl' must be an absolute HTTP or HTTPS URL.")
                .ValidateOnStart();

            return builder;
        }
    }
}
