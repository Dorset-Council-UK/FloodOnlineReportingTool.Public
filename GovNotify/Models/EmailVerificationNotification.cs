namespace FloodOnlineReportingTool.GovNotify.Models;

public sealed record EmailVerificationNotification
{
    public required string EmailAddress { get; init; }
    public required bool FromDevelopment { get; init; }
    public required string ContactDisplayName { get; init; }
    public required string VerifyCode { get; init; }
};