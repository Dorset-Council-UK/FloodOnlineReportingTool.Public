namespace FloodOnlineReportingTool.Database.Services;

public interface IInvestigationRequestEmailSender
{
    Task<string> SendInvestigationRequestNotification(string recordReference, string contactDisplayName, string contactEmail, Guid recordGuid, DateTimeOffset reportDate);
}
