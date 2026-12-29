namespace FloodOnlineReportingTool.GovNotify.Models;

public sealed record EmailVerificationLinkNotification
{
    public required string EmailAddress { get; init; }
    public required bool FromDevelopment { get; init; }
    public required string ContactDisplayName { get; init; }
    public required string RequesterName { get; init; }
    public required Uri VerifyLink { get; init; }
};