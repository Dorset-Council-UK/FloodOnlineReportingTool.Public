using FloodOnlineReportingTool.GovNotify.Exceptions;
using FloodOnlineReportingTool.GovNotify.Models;
using FloodOnlineReportingTool.GovNotify.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Notify.Client;

namespace FloodOnlineReportingTool.GovNotify.Services;

public sealed class GovNotifyClient(
    ILogger<GovNotifyClient> logger,
    IOptions<GovNotifyOptions> options,
    NotificationClient notificationClient
) : IGovNotifyClient
{
    private readonly GovNotifyOptions _govNotifyOptions = options.Value;

    /// <summary>
    ///     <para>Send an email to the specified email address via GovNotify.</para>
    ///     <para>If there is a problem pass the exception back up.</para>
    /// </summary>
    /// <remarks>
    /// Error codes are documented at <see href="https://docs.notifications.service.gov.uk/net.html#send-an-email-error-codes">Error Codes</see>
    /// </remarks>
    private async Task<string> SendEmail(string emailAddress, string templateId, Dictionary<string, dynamic>? personalisation, string? clientReference = null, string? emailReplyToId = null, string? oneClickUnsubscribeURL = null)
    {
        var response = await notificationClient
            .SendEmailAsync(emailAddress, templateId, personalisation, clientReference, emailReplyToId, oneClickUnsubscribeURL);

        logger.LogInformation("Email sent with GovNotify response ID {ResponseId}", response.id);

        return response.id;
    }

    public async Task<string> SendReportSubmittedNotification(ReportSubmittedNotification notification)
    {
        var templateId = _govNotifyOptions.Templates?.ReportSubmitted
            ?? throw new GovNotifyConfigurationException($"Missing Gov Notify template for {nameof(GovNotifyTemplates.ReportSubmitted)}");

        Dictionary<string, dynamic> personalisation = new(StringComparer.CurrentCulture)
        {
            { "from_development", notification.FromDevelopment },
            { "display_name", notification.DisplayName },
            { "record_reference", notification.RecordReference },
            { "can_edit", notification.CanEdit },
            { "edit_url", $"[edit your report]({notification.EditUrl.AbsoluteUri})" },
            { "contact_type", notification.ContactType  },
            { "location_description", notification.LocationDescription},
            { "flood_location_url", $"[on Dorset Explorer]({notification.DorsetExplorerUrl.AbsoluteUri})" },
            { "report_date", notification.ReportDate },
        };

        return await SendEmail(notification.EmailAddress, templateId, personalisation);
    }

    public async Task<string> SendReportSubmittedCopyNotification(ReportSubmittedCopyNotification notification)
    {
        var templateId = _govNotifyOptions.Templates?.ReportSubmittedCopy
            ?? throw new GovNotifyConfigurationException($"Missing Gov Notify template for {nameof(GovNotifyTemplates.ReportSubmittedCopy)}");

        Dictionary<string, dynamic> personalisation = new(StringComparer.CurrentCulture)
        {
            { "from_development", notification.FromDevelopment },
            { "display_name", notification.DisplayName },
            { "record_reference", notification.RecordReference },
            { "contact_type", notification.ContactType  },
            { "location_description", notification.LocationDescription},
            { "flood_location_url", $"[on Dorset Explorer]({notification.DorsetExplorerUrl.AbsoluteUri})" },
            { "report_date", notification.ReportDate },
        };

        return await SendEmail(notification.EmailAddress, templateId, personalisation);
    }

    public async Task<string> SendInvestigationRequestNotification(InvestigationRequestNotification notification)
    {
        var templateId = _govNotifyOptions.Templates?.RequestFullReport
            ?? throw new GovNotifyConfigurationException($"Missing Gov Notify template for {nameof(GovNotifyTemplates.RequestFullReport)}");

        Dictionary<string, dynamic> personalisation = new(StringComparer.CurrentCulture)
        {
            { "from_development", notification.FromDevelopment },
            { "display_name", notification.DisplayName },
            { "report_date", notification.ReportDate },
            { "record_reference", notification.RecordReference },
            { "investigation_url", $"[Tell us more about the flood]({notification.InvestigationUrl.AbsoluteUri})" },
        };

        return await SendEmail(notification.EmailAddress, templateId, personalisation);
    }

    public async Task<string> SendEmailVerificationNotification(EmailVerificationNotification notification)
    {
        var templateId = _govNotifyOptions.Templates?.VerifyEmailAddress
            ?? throw new GovNotifyConfigurationException($"Missing Gov Notify template for {nameof(GovNotifyTemplates.VerifyEmailAddress)}");

        Dictionary<string, dynamic> personalisation = new(StringComparer.CurrentCulture)
        {
            { "from_development", notification.FromDevelopment },
            { "contactDisplayName", notification.ContactDisplayName },
            { "VerifyCode", notification.VerifyCode },
        };

        return await SendEmail(notification.EmailAddress, templateId, personalisation);
    }

    public async Task<string> SendEmailVerificationLinkNotification(EmailVerificationLinkNotification notification)
    {
        var templateId = _govNotifyOptions.Templates?.VerifyEmailLinkAddress
            ?? throw new GovNotifyConfigurationException($"Missing Gov Notify template for {nameof(GovNotifyTemplates.VerifyEmailLinkAddress)}");

        Dictionary<string, dynamic> personalisation = new(StringComparer.CurrentCulture)
        {
            { "from_development", notification.FromDevelopment },
            { "contactDisplayName", notification.ContactDisplayName },
            { "requesterName", notification.RequesterName },
            { "VerifyLink", notification.VerifyLink },
        };

        return await SendEmail(notification.EmailAddress, templateId, personalisation);
    }

    public async Task<string> SendContactDeletedNotification(ContactDeletedNotification notification)
    {
        var tempalteId = _govNotifyOptions.Templates?.ConfirmContactDeleted
            ?? throw new GovNotifyConfigurationException($"Missing Gov Notify template for {nameof(GovNotifyTemplates.ConfirmContactDeleted)}");

        Dictionary<string, dynamic> personalisation = new(StringComparer.CurrentCulture)
        {
            { "from_development", notification.FromDevelopment },
            { "recordReference", notification.RecordReference },
        };

        return await SendEmail(notification.EmailAddress, tempalteId, personalisation);
    }

    public async Task<string> SendTestNotification(TestNotification notification)
    {
        var templateId = _govNotifyOptions.Templates?.TestNotification
            ?? throw new GovNotifyConfigurationException($"Missing Gov Notify template for {nameof(GovNotifyTemplates.TestNotification)}");

        Dictionary<string, dynamic> personalisation = new(StringComparer.CurrentCulture)
        {
            { "from_development", notification.FromDevelopment },
            { "test_message", notification.TestMessage },
        };

        return await SendEmail(notification.EmailAddress, templateId, personalisation);
    }

    public async Task<string> SendNewFloodEventTeamNotification(NewFloodEventTeamNotification notification)
    {
        var templateId = _govNotifyOptions.Templates?.NewFloodEventTeam
            ?? throw new GovNotifyConfigurationException($"Missing Gov Notify template for {nameof(GovNotifyTemplates.NewFloodEventTeam)}");

        Dictionary<string, dynamic> personalisation = new(StringComparer.CurrentCulture)
        {
            { "event_reference", notification.EventReference },
            { "from_development", notification.FromDevelopment },
            { "event_url", notification.EventUrl },
            { "event_title", notification.EventTitle },
            { "event_status", notification.EventStatus },
        };

        return await SendEmail(notification.EmailAddress, templateId, personalisation);
    }

    public Task<string> SendNewFloodEventYoursNotification(NewFloodEventYoursNotification notification)
    {
        var templateId = _govNotifyOptions.Templates?.NewFloodEventYours
            ?? throw new GovNotifyConfigurationException($"Missing Gov Notify template for {nameof(GovNotifyTemplates.NewFloodEventYours)}");

        Dictionary<string, dynamic> personalisation = new(StringComparer.CurrentCulture)
        {
            { "from_development", notification.FromDevelopment },
            { "event_reference", notification.EventReference },
            { "display_name", notification.DisplayName },
            { "event_title", notification.EventTitle },
            { "event_url", notification.EventUrl.AbsoluteUri },
        };

        return SendEmail(notification.EmailAddress, templateId, personalisation);
    }

    public Task<string> SendNewFloodReportTeamNotification(NewFloodReportTeamNotification notification)
    {
        var templateId = _govNotifyOptions.Templates?.NewFloodReportTeam
            ?? throw new GovNotifyConfigurationException($"Missing Gov Notify template for {nameof(GovNotifyTemplates.NewFloodReportTeam)}");

        Dictionary<string, dynamic> personalisation = new(StringComparer.CurrentCulture)
        {
            { "record_reference", notification.RecordReference },
            { "from_development", notification.FromDevelopment },
            { "record_url", notification.RecordUrl },
        };
        return SendEmail(notification.EmailAddress, templateId, personalisation);
    }
}