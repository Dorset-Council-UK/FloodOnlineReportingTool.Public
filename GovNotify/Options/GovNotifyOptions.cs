namespace FloodOnlineReportingTool.GovNotify.Options;

public sealed class GovNotifyOptions
{
    public const string SectionName = "GovNotify";

    public string? ApiKey { get; init; }
    public GovNotifyTemplates? Templates { get; init; }
}