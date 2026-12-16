namespace FloodOnlineReportingTool.GovNotify.Models;

public sealed record InvestigationRequestNotification
{
    public required string EmailAddress { get; init; }
    public required bool FromDevelopment { get; init; }
    public required string DisplayName { get; init; }
    public required string ReportDate { get; init; }
    public required string RecordReference { get; init; }
    public required Uri InvestigationUrl { get; init; }
};