using FloodOnlineReportingTool.Database.Options;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Database.Services;

namespace Messaging;

public static class MessagingServiceExtensions
{
    public static IServiceCollection AddMessagingServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GISOptions>(configuration.GetSection(GISOptions.SectionName));
        services.AddInvestigationNotifications(configuration);
        services.AddBoundaryApi(configuration);
        services
            .AddScoped<ICommonRepository, CommonRepository>()
            .AddScoped<IFloodReportSourceRepository, FloodReportSourceRepository>()
            .AddScoped<IUserContext, UserContext>()
            .AddScoped<ISubscribeRecordRepository, SubscribeRecordRepository>();
        return services;
    }
}
