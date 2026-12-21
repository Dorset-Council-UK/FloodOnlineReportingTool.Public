namespace FloodOnlineReportingTool.Database.Options;

public record GISOptions
{
    public const string SectionName = "GIS";

    public required string ApiKey { get; set; }
    public string? PathBase { get; set; }
    public required Uri BaseUrl { get; set; }
    public required Uri AddressSearchUrl { get; set; }
    public required Uri NearestAddressesUrl { get; set; }
    public required int AccessTokenIssueDurationMonths { get; set; }
    public required string OSApiKey { get; set; }
    public string? OSLicenceNumber { get; set; }
    public required int DataRetentionYears { get; set; }
    public required string WebStatisticsProviderName { get; set; }
    public required Uri WebStatisticsProviderUrl { get; set; }
}
