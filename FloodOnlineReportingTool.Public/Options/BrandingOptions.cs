namespace FloodOnlineReportingTool.Public.Options;

public class BrandingOptions
{
    public const string SectionName = "Branding";

    public required string LogoUrl { get; set; }

    public required string LogoHref { get; set; }

    public required string OrganisationName { get; set; }
}
