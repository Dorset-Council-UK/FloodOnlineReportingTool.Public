using FloodOnlineReportingTool.Contracts.Shared;

namespace Messaging.Options;

public class PublicOptions
{
    public const string SectionName = "Public";

    public required Customer Customer { get; init; }
}
