using FloodOnlineReportingTool.Database.Models.API;

namespace FloodOnlineReportingTool.Database.Repositories;

public interface ISearchRepository
{
    Task<IList<ApiAddress>> AddressSearch(string postcode, Uri? referer, CancellationToken ct);
    Task IsAddressSearchAvailable(Uri? referer, CancellationToken ct);
    Task<string?> GetNearestPostcode(double easting, double northing, Uri? referer, CancellationToken ct);
    Task IsNearestAddressAvailable(Uri? referer, CancellationToken ct);
}
