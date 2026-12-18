namespace FloodOnlineReportingTool.Database.Options;

public record FortPublicOptions
{
    public const string SectionName = "FortPublic";

    public required string PathBase { get; init; }
    public required Uri BaseUrl { get; init; }
    public required AddressingOptions Addressing { get; init; }
    public required int AccessTokenIssueDurationMonths { get; init; } = 6;
    public required string OSApiKey { get; init; }
    public string? OSLicenceNumber { get; init; } = string.Empty;
    public required int DataRetentionYears { get; init; } = 7;
    public required string WebStatisticsProviderName { get; init; } = "Microsoft Application Insights";
    public required Uri WebStatisticsProviderUrl { get; init; } = new Uri("https://azure.microsoft.com/en-us/products/monitor");
}
