namespace FloodOnlineReportingTool.Database.Options;

public record AddressingOptions
{
    public const string SectionName = "Addressing";

    public required string ApiKey { get; init; }
    public required Uri AddressSearchUrl { get; init; }
    public required Uri NearestAddressesUrl { get; init; }
}
