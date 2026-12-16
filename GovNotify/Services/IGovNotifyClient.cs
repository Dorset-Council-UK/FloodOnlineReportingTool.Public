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

    /// <summary>
    /// Sends a notification email to the contact containing a code to verify their email address
    /// </summary>
    Task<string> SendEmailVerificationNotification(EmailVerificationNotification notification);

    /// <summary>
    /// Sends a notification email to the contact containing a link to verify their email address
    /// </summary>
    Task<string> SendEmailVerificationLinkNotification(EmailVerificationLinkNotification notification);

    /// <summary>
    /// Sends a notification email to the contact confirming that their details have been deleted
    /// </summary>
    Task<string> SendContactDeletedNotification(ContactDeletedNotification notification);

    /// <summary>
    /// Sends a test notification email to the specified email address
    /// </summary>
    Task<string> SendTestNotification(TestNotification notification);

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