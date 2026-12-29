using FloodOnlineReportingTool.GovNotify.Exceptions;
using FloodOnlineReportingTool.GovNotify.Options;
using FloodOnlineReportingTool.GovNotify.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Notify.Client;
using Notify.Interfaces;

namespace Microsoft.AspNetCore.Builder;

public static class GovNotifyExtensions
{
    private const string GovNotifyClientName = "GovNotifyClient";

    extension(IHostApplicationBuilder builder)
    {
        public IHostApplicationBuilder AddGovNotify()
        {
            var section = builder.Configuration.GetSection(GovNotifyOptions.SectionName);
            if (!section.Exists())
            {
                throw new GovNotifyConfigurationException($"Missing Gov Notify configuration section `{GovNotifyOptions.SectionName}`");
            }

            builder.Services.Configure<GovNotifyOptions>(section);

            var govNotifyOptions = section.Get<GovNotifyOptions>()
                ?? throw new GovNotifyConfigurationException($"Missing Gov Notify options for `{GovNotifyOptions.SectionName}` section");

            if (string.IsNullOrWhiteSpace(govNotifyOptions.ApiKey))
            {
                throw new GovNotifyConfigurationException($"Missing Gov Notify `ApiKey` for `{GovNotifyOptions.SectionName}` section");
            }

            if (govNotifyOptions.Templates is null)
            {
                throw new GovNotifyConfigurationException($"Missing Gov Notify `Templates` for `{GovNotifyOptions.SectionName}` section");
            }

            builder.Services
                .AddGovNotifyHttpClient()
                .AddGovNotifyHttpClientWrapper()
                .AddGovNotifyNotificationClient(govNotifyOptions.ApiKey)
                .AddScoped<IGovNotifyClient, GovNotifyClient>();

            return builder;
        }
    }

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Setup the GovNotify HttpClient using the HttpClientFactory
        /// </summary>
        /// <remarks>Uses Microsoft's Http resilience library <see href="https://www.nuget.org/packages/Microsoft.Extensions.Http.Resilience/">Microsoft.Extensions.Http.Resilience</see></remarks>
        private IServiceCollection AddGovNotifyHttpClient()
        {
            services
                .AddHttpClient(GovNotifyClientName)
                .AddStandardResilienceHandler();

            return services;
        }

        /// <summary>
        /// Setup the GovNotify HttpClientWrapper using the HttpClientFactory
        /// </summary>
        private IServiceCollection AddGovNotifyHttpClientWrapper()
        {
            services.AddTransient<IHttpClient>(serviceProvider =>
            {
                var httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
                var httpClient = httpClientFactory.CreateClient(GovNotifyClientName);
                return new HttpClientWrapper(httpClient);
            });

            return services;
        }

        /// <summary>
        /// Setup the GovNotify NotificationClient using the configured HttpClientWrapper
        /// </summary>
        private IServiceCollection AddGovNotifyNotificationClient(string apiKey)
        {
            services.AddTransient<NotificationClient>(serviceProvider =>
            {
                var httpClientWrapper = serviceProvider.GetRequiredService<IHttpClient>();
                return new NotificationClient(httpClientWrapper, apiKey);
            });

            return services;
        }
    }
}