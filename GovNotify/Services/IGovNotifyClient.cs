using FloodOnlineReportingTool.GovNotify.Models;

namespace FloodOnlineReportingTool.GovNotify.Services;

public interface IGovNotifyClient
{
    /// <summary>
    /// Sends a notification email when a user submits a flood report, summarising the report and explaining how to make changes.
    /// </summary>
    Task<string> SendReportSubmittedNotification(ReportSubmittedNotification notification);

    /// <summary>
    /// Sends a requested copy of a flood report, summarising the report and explaining what happens next.
    /// </summary>
    Task<string> SendReportSubmittedCopyNotification(ReportSubmittedCopyNotification notification);

    /// <summary>
    /// Sends a notification email to the report owner requesting more information about their flood report.
    /// </summary>
    Task<string> SendInvestigationRequestNotification(InvestigationRequestNotification notifiation);

    // Account notifications
    Task<string> SendEmailVerificationNotification(string emailAddress, bool fromDevelopment, string contactEmail, string contactDisplayName, int? verificationCode, DateTimeOffset verificationExpiryUtc);
    Task<string> SendEmailVerificationLinkNotification(string emailAddress, bool fromDevelopment, string contactEmail, string contactDisplayName, string requesterName, string verificationLink, DateTimeOffset verificationExpiryUtc);

    // Contact notifications
    Task<string> SendContactDeletedNotification(string emailAddress, bool fromDevelopment, string contactType, string contactEmail, string contactDisplayName, string recordReference);

    // Test notifications
    Task<string> SendTestNotification(string emailAddress, bool fromDevelopment, string targetEmail, string testMessage);

    /// <summary>
    /// Sends a notification email to the team when a new flood event is created</para>
    /// </summary>
    Task<string> SendNewFloodEventTeamNotification(string emailAddress, bool fromDevelopment, string eventReference, string eventUrl, string eventTitle, string eventStatus);

    /// <summary>
    /// Sends a notification email to the user when a new flood event is created</para>
    /// </summary>
    Task<string> SendNewFloodEventYoursNotification(string emailAddress, bool fromDevelopment, string eventReference, string displayName, string eventUrl);

    /// <summary>
    /// Sends a notification email to the team when a new flood report is created</para>
    /// </summary>
    Task<string> SendNewFloodReportTeamNotification(NewFloodReportTeamNotification notification);
}