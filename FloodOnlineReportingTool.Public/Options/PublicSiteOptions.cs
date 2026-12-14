namespace FloodOnlineReportingTool.Public.Options;

public class PublicSiteOptions
{
    public const string SectionName = "PublicSite";

    public required Uri BaseUrl { get; init; }
}
