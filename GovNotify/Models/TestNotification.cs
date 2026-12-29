namespace FloodOnlineReportingTool.GovNotify.Models;

public sealed record TestNotification
{
    public required string EmailAddress { get; init; }
    public required bool FromDevelopment { get; init; }
    public required string TestMessage { get; init; }
};