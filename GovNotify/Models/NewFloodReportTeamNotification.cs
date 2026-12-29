namespace FloodOnlineReportingTool.GovNotify.Models;

public sealed record NewFloodReportTeamNotification
{
    public required string EmailAddress { get; init; }
    public required bool FromDevelopment { get; init; }
    public required string RecordReference { get; init; }
    public required string RecordUrl { get; init; }
};