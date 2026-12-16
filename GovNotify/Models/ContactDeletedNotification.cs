namespace FloodOnlineReportingTool.GovNotify.Models;

public sealed record ContactDeletedNotification
{
    public required string EmailAddress { get; init; }
    public required bool FromDevelopment { get; init; }
    public required string RecordReference { get; init; }
};