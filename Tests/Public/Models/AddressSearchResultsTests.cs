using FloodOnlineReportingTool.Database.Models.API;
using FloodOnlineReportingTool.Public.Models.FloodReport.Create;

namespace Tests.Public.Models;

public class AddressSearchResultsTests
{
    private static ApiAddress Address(long uprn, string? authority) => new()
    {
        UPRN = uprn,
        ConcatenatedAddress = "Example address",
        Postcode = "DT1 1AA",
        LocalAuthorityName = authority,
    };

    [Fact]
    public void Filter_ReturnsOnlyAllowedAddresses_AndMarksExcludedResults()
    {
        var addresses = new[] { Address(1, " dorset "), Address(2, "Somerset"), Address(3, "WILTSHIRE") };

        var result = AddressSearchResults.Filter(addresses, " Dorset, Wiltshire ");

        Assert.Equal(new long[] { 1, 3 }, result.Addresses.Select(address => address.UPRN));
        Assert.True(result.HasOutOfRangeAddresses);
        Assert.False(result.HasUnknownAuthorityAddresses);
    }

    [Fact]
    public void Filter_ReturnsEmptyWithoutFlags_WhenNoAddressesFound()
    {
        var result = AddressSearchResults.Filter([], "Dorset");

        Assert.Empty(result.Addresses);
        Assert.False(result.HasOutOfRangeAddresses);
        Assert.False(result.HasUnknownAuthorityAddresses);
    }

    [Fact]
    public void Filter_MarksOutOfRange_WhenAllAddressesAreOutsideArea()
    {
        var result = AddressSearchResults.Filter([Address(1, "Somerset")], "Dorset");

        Assert.Empty(result.Addresses);
        Assert.True(result.HasOutOfRangeAddresses);
        Assert.False(result.HasUnknownAuthorityAddresses);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Filter_MarksUnknownAuthority_WhenAuthorityIsMissing(string? authority)
    {
        var result = AddressSearchResults.Filter([Address(1, authority)], "Dorset");

        Assert.Empty(result.Addresses);
        Assert.True(result.HasUnknownAuthorityAddresses);
        Assert.False(result.HasOutOfRangeAddresses);
    }

    [Fact]
    public void Filter_PreservesUnknownAndOutOfRangeFlags_WhenBothOccur()
    {
        var result = AddressSearchResults.Filter([Address(1, null), Address(2, "Somerset")], "Dorset");

        Assert.Empty(result.Addresses);
        Assert.True(result.HasUnknownAuthorityAddresses);
        Assert.True(result.HasOutOfRangeAddresses);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" , , ")]
    public void Filter_Throws_WhenNoAuthoritiesConfigured(string allowedAuthorities)
    {
        Assert.Throws<InvalidOperationException>(() => AddressSearchResults.Filter([], allowedAuthorities));
    }
}
