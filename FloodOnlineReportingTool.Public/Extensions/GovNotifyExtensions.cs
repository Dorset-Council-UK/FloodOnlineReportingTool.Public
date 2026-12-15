using FloodOnlineReportingTool.Database.Services;
using FloodOnlineReportingTool.Public.Options;
using FloodOnlineReportingTool.Public.Services;

#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Microsoft.AspNetCore.Builder;
#pragma warning restore IDE0130 // Namespace does not match folder structure

internal static class GovNotifyExtensions
{
    public static TBuilder AddGovNotify<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.AddOptions_Required<GovNotifyOptions>(GovNotifyOptions.SectionName);
        builder.Services
            .AddInvestigationNotifications(builder.Configuration)
            .AddScoped<IGovNotifyEmailSender, GovNotifyEmailSender>();

        return builder;
    }
}
