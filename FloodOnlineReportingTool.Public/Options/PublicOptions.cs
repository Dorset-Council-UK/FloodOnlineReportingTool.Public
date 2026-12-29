using FloodOnlineReportingTool.Contracts.Shared;

namespace FloodOnlineReportingTool.Public.Options;

public class PublicOptions
{
    public const string SectionName = "Public";

    public required Customer Customer { get; init; }

    public string AllowedLocalAuthorities { get; init; } = string.Empty;
}
