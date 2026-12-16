namespace FloodOnlineReportingTool.GovNotify.Options;

public sealed class GovNotifyTemplates
{
    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Public > Test Email</para>
    ///     <para>This template is used to send the test notification only</para>
    /// </summary>
    public string? TestNotification { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Public > Flood Report Submitted Notification</para>
    ///     <para>This template is used when a user submits a report and summarises their report and tells them how they can make changes</para>
    /// </summary>  
    public string? ReportSubmitted { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Public > Flood Report Submitted Notification (carbon copy)</para>
    ///     <para>This template is used when we are asked to send a copy of a report and summarises the report and tells them what happens next</para>
    /// </summary> 
    public string? ReportSubmittedCopy { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Public > Email Verification Notification</para>
    ///     <para>This template is used whenever an email address is added or changed.</para>
    ///     <para>The recipient is able to verify the email if not added in error and will be given the rights set out in the notification.</para>
    /// </summary>
    public string? VerifyEmailAddress { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Public > Email Verification Notification - Link</para>
    ///     <para>This template is used whenever an email address is added or changed and the user is not present.</para>
    ///     <para>The recipient is able to verify the email if not added in error and will be given the rights set out in the notification.</para>
    /// </summary>
    public string? VerifyEmailLinkAddress { get; init; }


    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Public > Contact details deleted</para>
    ///     <para>This template is used to let the contact know that their details have been removed.</para>
    /// </summary>
    public string? ConfirmContactDeleted { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Public > ??</para>
    ///     <para>This template is used to message the user if they need to agree to the data protection statement</para>
    ///     <para>(nomrally this would follow an update to the terms and conditions)</para>
    /// </summary>
    public string? RequestDpaUpdate { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Public > ??</para>
    ///     <para>This template is used to confirm that the user will not get notifications but can still edit and change the notification settings</para>
    /// </summary>
    public string? Unsubscribe { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Public > Flood Investigation Request</para>
    ///     <para>This template is used to send the report owner a request for more information</para>
    /// </summary>
    public string? RequestFullReport { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Public > ??</para>
    ///     <para>This template is used to send a report owner an update about the status of thier record</para>
    /// </summary>
    public string? SendStatusUpdate { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Public > ??</para>
    ///     <para>This template is used to email the report owner a comment from a flood risk manager</para>
    /// </summary>
    public string? SendPublicComment { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Public > ??</para>
    ///     <para>This template is used to email the reporter a copy of thier report on demand</para>
    /// </summary>
    public string? SendCopyOfReport { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Public > ??</para>
    ///     <para>This template is used to notify the user that their report has been marked for deletion</para>
    /// </summary>
    public string? RecordDeletion { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Risk Management > New Flood Event (Team)</para>
    ///     <para>This template is used to notify the team when a new flood event is created</para>
    /// </summary>
    public string? NewFloodEventTeam { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Risk Management > New Flood Event (Yours)</para>
    ///     <para>This template is used to notify the user when a new flood event is created</para>
    /// </summary>
    public string? NewFloodEventYours { get; init; }

    /// <summary>
    ///     <para>GovNotify template Id under New FORT > Risk Management > New Flood Report (Team)</para>
    ///     <para>This template is used to notify the team when a new flood report is created</para>
    /// </summary>
    public string? NewFloodReportTeam { get; init; }
}