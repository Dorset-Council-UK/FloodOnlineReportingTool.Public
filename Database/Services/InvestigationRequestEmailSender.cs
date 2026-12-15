using System.Globalization;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Notify.Client;

namespace FloodOnlineReportingTool.Database.Services;

public sealed class InvestigationRequestEmailSender(
    ILogger<InvestigationRequestEmailSender> logger,
    IHostEnvironment environment,
    NotificationClient notificationClient,
    InvestigationNotificationSettings settings) : IInvestigationRequestEmailSender
{
    public const string InvestigationPath = "floodreport/investigation";

    public async Task<string> SendInvestigationRequestNotification(string recordReference, string contactDisplayName, string contactEmail, Guid recordGuid, DateTimeOffset reportDate)
    {
        var personalisation = new Dictionary<string, dynamic>(StringComparer.CurrentCulture)
        {
            { "from_development", environment.IsDevelopment() },
            { "display_name", contactDisplayName },
            { "contactEmail", contactEmail },
            { "record_reference", recordReference },
            { "investigation_url", $"[Tell us more about the flood]({new Uri(settings.PublicSiteBaseUrl, $"{InvestigationPath}/{recordGuid:D}").AbsoluteUri})" },
            { "report_date", reportDate.ToString("d MMMM yyyy", CultureInfo.CurrentCulture) },
        };

        var response = await notificationClient.SendEmailAsync(contactEmail, settings.TemplateId, personalisation);
        logger.LogInformation("Email sent with GovNotify response ID {ResponseId}", response.id);
        return response.id;
    }
}

public sealed record InvestigationNotificationSettings(Uri PublicSiteBaseUrl, string TemplateId);
