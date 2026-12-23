using FloodOnlineReportingTool.Database.Models.API;

namespace FloodOnlineReportingTool.Public.Models.FloodReport.Create;

public sealed record AddressSearchResults(
    IList<ApiAddress> Addresses,
    bool HasOutOfRangeAddresses,
    bool HasUnknownAuthorityAddresses)
{
    public static AddressSearchResults Filter(IEnumerable<ApiAddress> addresses, string allowedLocalAuthorities)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        ArgumentNullException.ThrowIfNull(allowedLocalAuthorities);

        var allowed = allowedLocalAuthorities
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (allowed.Count == 0)
        {
            throw new InvalidOperationException("'Public:AllowedLocalAuthorities' must contain at least one local authority name.");
        }

        var matches = new List<ApiAddress>();
        bool hasOutOfRangeAddresses = false;
        bool hasUnknownAuthorityAddresses = false;
        foreach (var address in addresses)
        {
            if (string.IsNullOrWhiteSpace(address.LocalAuthorityName))
            {
                hasUnknownAuthorityAddresses = true;
            }
            else if (allowed.Contains(address.LocalAuthorityName.Trim()))
            {
                matches.Add(address);
            }
            else
            {
                hasOutOfRangeAddresses = true;
            }
        }

        return new(matches, hasOutOfRangeAddresses, hasUnknownAuthorityAddresses);
    }
}
