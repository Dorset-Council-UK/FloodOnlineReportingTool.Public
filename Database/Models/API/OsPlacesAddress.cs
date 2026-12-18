namespace FloodOnlineReportingTool.Database.Models.API;

/// <summary>
/// A delivery point address (DPA) returned by OS Places.
/// </summary>
internal sealed record OsPlacesAddress
{
    public string? UPRN { get; init; }
    public string? ADDRESS { get; init; }
    public string? POSTCODE { get; init; }
    public double? X_COORDINATE { get; init; }
    public double? Y_COORDINATE { get; init; }
    public string? CLASSIFICATION_CODE_DESCRIPTION { get; init; }
    public string? CLASSIFICATION_CODE { get; init; }
}
