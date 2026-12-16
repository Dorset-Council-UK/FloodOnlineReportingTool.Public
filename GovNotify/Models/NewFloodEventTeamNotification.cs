namespace FloodOnlineReportingTool.GovNotify.Models;

public sealed record NewFloodEventTeamNotification
{
    public required string EmailAddress { get; init; }
    public required bool FromDevelopment { get; init; }
    public required string EventReference { get; init; }
    public required string EventUrl { get; init; }
    public required string EventTitle { get; init; }
    public required string EventStatus { get; init; }
};