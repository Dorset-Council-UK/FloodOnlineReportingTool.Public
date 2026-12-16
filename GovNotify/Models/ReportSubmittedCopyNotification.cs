namespace FloodOnlineReportingTool.GovNotify.Models;

public sealed record ReportSubmittedCopyNotification
{
    public required string EmailAddress { get; init; }
    public required bool FromDevelopment { get; init; }
    public required string RecordReference { get; init; }
    public required string ContactType { get; init; }
    public required string DisplayName { get; init; }
    public required string LocationDescription { get; init; }
    public required Uri DorsetExplorerUrl { get; init; }
    public required string ReportDate { get; init; }
}