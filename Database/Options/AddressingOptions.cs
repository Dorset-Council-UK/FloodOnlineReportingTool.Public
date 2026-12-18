namespace FloodOnlineReportingTool.Database.Options;

public record AddressingOptions
{
    public const string SectionName = "Addressing";

    public required string ApiKey { get; init; }
    public string? AddressSearchUrl { get; init; }
    public string? NearestAddressesUrl { get; init; }
    public CustomAddressEndpointOptions CustomAddressSearch { get; init; } = new();
    public CustomAddressEndpointOptions CustomNearestAddresses { get; init; } = new();
}

public sealed record CustomAddressEndpointOptions
{
    public Dictionary<string, string> QueryParameters { get; init; } = new(StringComparer.Ordinal);
    public string? ApiKey { get; init; }
    public string? ApiKeyName { get; init; }
    public string? ApiKeyLocation { get; init; }
    public string? ResultsPointer { get; init; }
    public Dictionary<string, string> Fields { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
