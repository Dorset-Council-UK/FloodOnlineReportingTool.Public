namespace FloodOnlineReportingTool.Database.Models.API;

/// <summary>
/// An immutable record to hold the Address search or Nearest address search API data
/// </summary>
public record ApiAddress
{
    public long UPRN { get; init; }
    public required string ConcatenatedAddress { get; init; }
    public required string Postcode { get; init; }
    public string? PrimaryClassification { get; init; }
    public string? SecondaryClassification { get; init; }
    public double Easting { get; init; }
    public double Northing { get; init; }
}
