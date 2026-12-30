using FloodOnlineReportingTool.Database.Models.Flood;
using FloodOnlineReportingTool.Public.Models.FloodReport.Create;
using PropertyTypePage = FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Create.PropertyType;

namespace Tests.Public.Components.Pages.FloodReport.Create;

public class PropertyTypeTests
{
    public static IEnumerable<TheoryDataRow<string?, string?, Guid?>> ClassificationCases =>
    [
        new("Residential", null, FloodImpactIds.Residential),
        new("Other", "residential", FloodImpactIds.Residential),
        new("Residential, Other", null, FloodImpactIds.Residential),
        new("Commercial", null, FloodImpactIds.Commercial),
        new("Other", "COMMERCIAL", FloodImpactIds.Commercial),
        new("Commercial, Commercial and Leisure - Applicable to recreational sites and enterprises, Retail", null, FloodImpactIds.Commercial),
        new("Residential", "Commercial", null),
        new("Commercial and Residential", "Other", null),
        new("Other", "Retail", FloodImpactIds.PropertyTypeOther),
        new(null, null, FloodImpactIds.PropertyTypeOther),
        new(" ", "", FloodImpactIds.PropertyTypeOther),
    ];

    [Theory]
    [MemberData(nameof(ClassificationCases))]
    public void GetPropertyType_SelectsAccordingToBothClassifications(string? primary, string? secondary, Guid? expected)
    {
        var extraData = new ExtraData { PrimaryClassification = primary, SecondaryClassification = secondary };

        var result = PropertyTypePage.GetPropertyType(extraData);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void GetPropertyType_PreservesPreviouslySelectedPropertyType()
    {
        var extraData = new ExtraData
        {
            PropertyType = FloodImpactIds.PropertyTypeOther,
            PrimaryClassification = "Residential",
            SecondaryClassification = "Commercial",
        };

        var result = PropertyTypePage.GetPropertyType(extraData);

        Assert.Equal(FloodImpactIds.PropertyTypeOther, result);
    }
}
