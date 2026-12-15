using FloodOnlineReportingTool.Database.Services;
using Microsoft.Extensions.Configuration;
using Notify.Client;
using Notify.Interfaces;

namespace Microsoft.Extensions.DependencyInjection;

public static class InvestigationNotificationExtensions
{
    public static IServiceCollection AddInvestigationNotifications(this IServiceCollection services, IConfiguration configuration)
    {
        var apiKey = configuration["GovNotify:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("GovNotify:ApiKey is required.");
        }

        var templateId = configuration["GovNotify:Templates:RequestFullReport"];
        if (string.IsNullOrWhiteSpace(templateId))
        {
            throw new InvalidOperationException("GovNotify:Templates:RequestFullReport is required.");
        }

        if (!Uri.TryCreate(configuration["PublicSite:BaseUrl"], UriKind.Absolute, out var publicSiteUrl)
            || publicSiteUrl.Scheme != Uri.UriSchemeHttps || publicSiteUrl.PathAndQuery != "/" || publicSiteUrl.Fragment != "")
        {
            throw new InvalidOperationException("PublicSite:BaseUrl must be an HTTPS host URL without a path, query string or fragment.");
        }

        var pathBase = configuration["GIS:PathBase"]?.Trim('/') ?? string.Empty;
        var baseUrl = new Uri(publicSiteUrl, pathBase.Length == 0 ? "" : $"{pathBase}/");
        services.AddSingleton(new InvestigationNotificationSettings(baseUrl, templateId));
        services.AddHttpClient("GovNotifyClient").AddStandardResilienceHandler();
        services.AddTransient<IHttpClient>(provider => new HttpClientWrapper(provider.GetRequiredService<IHttpClientFactory>().CreateClient("GovNotifyClient")));
        services.AddTransient(provider => new NotificationClient(provider.GetRequiredService<IHttpClient>(), apiKey));
        services.AddScoped<IInvestigationRequestEmailSender, InvestigationRequestEmailSender>();
        return services;
    }
}
