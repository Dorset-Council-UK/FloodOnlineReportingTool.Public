using FloodOnlineReportingTool.Public.Tests.BrowserTests.PageObjects.FloodReport.Create;
using System.Text.RegularExpressions;
using Xunit;

namespace FloodOnlineReportingTool.Public.Tests.BrowserTests.Tests.FloodReport.Create;

public partial class Index : BrowserPageTest
{
    [GeneratedRegex(@"[a-z]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 500)]
    private static partial Regex RegexAnyText { get; }

    [Fact]
    public async Task Page_HasTitle()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await Expect(Page).ToHaveTitleAsync("Affected property or location");
    }

    [Fact]
    public async Task BackLink_ShouldNavigateToHomePage_WhenNotFromSummary()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await pom.BackLink.ClickAsync();
        await Expect(Page).ToHaveURLAsync("/floodreport");
    }

    [Fact]
    public async Task BackLink_ShouldNavigateToSummaryPage_WhenFromSummary()
    {
        var pom = new IndexPage(Page);
        await pom.Goto(fromSummary: true);
        await pom.BackLink.ClickAsync();
        await Expect(Page).ToHaveURLAsync("/floodreport/summary");
    }

    [Fact]
    public async Task IsAddressFieldset_ShouldBeVisible()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await Expect(pom.IsAddressFieldset).ToBeVisibleAsync();
    }

    [Fact]
    public async Task IsAddressHint_ShouldBeVisible()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await Expect(pom.IsAddressHint).ToBeVisibleAsync();
        await Expect(pom.IsAddressHint).ToHaveTextAsync(RegexAnyText);
    }

    [Fact]
    public async Task IsAddressErrorMessage_ShouldNotBeVisible()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await Expect(pom.IsAddressErrorMessage).Not.ToBeVisibleAsync();
    }

    [Fact]
    public async Task IsAddressYesRadioButton_ShouldBeVisible()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await Expect(pom.IsAddressYesRadioButton).ToBeVisibleAsync();
    }

    [Fact]
    public async Task IsAddressNoRadioButton_ShouldBeVisible()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await Expect(pom.IsAddressNoRadioButton).ToBeVisibleAsync();
    }

    [Fact]
    public async Task IsAddressRadioButtons_ShouldNotBeSelected_WhenPageLoads()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await Expect(pom.IsAddressYesRadioButton).Not.ToBeCheckedAsync();
        await Expect(pom.IsAddressNoRadioButton).Not.ToBeCheckedAsync();
    }

    [Fact]
    public async Task IsAddressYesRadioButton_ShouldBeSelected_WhenClicked()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await pom.IsAddressYesRadioButton.ClickAsync();
        await Expect(pom.IsAddressYesRadioButton).ToBeCheckedAsync();
        await Expect(pom.IsAddressNoRadioButton).Not.ToBeCheckedAsync();
    }

    [Fact]
    public async Task IsAddressNoRadioButton_ShouldBeSelected_WhenClicked()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await pom.IsAddressNoRadioButton.ClickAsync();
        await Expect(pom.IsAddressYesRadioButton).Not.ToBeCheckedAsync();
        await Expect(pom.IsAddressNoRadioButton).ToBeCheckedAsync();
    }

    [Fact]
    public async Task ContinueButton_ShouldBeVisible()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await Expect(pom.ContinueButton).ToBeVisibleAsync();
        await Expect(pom.ContinueButton).ToHaveTextAsync("Continue");
    }

    [Fact]
    public async Task ErrorMessage_ShouldBeVisible_WhenContinuingAndNothingSelected()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await pom.ContinueButton.ClickAsync();
        await Expect(pom.IsAddressErrorMessage).ToBeVisibleAsync();
        await Expect(pom.IsAddressErrorMessage).ToHaveTextAsync(RegexAnyText);
    }

    [Fact]
    public async Task Continue_WithPostCodeYes_ShouldGotoPostCodePage()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await pom.IsAddressYesRadioButton.ClickAsync();
        await pom.ContinueButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync("/floodreport/create/postcode");
    }

    [Fact]
    public async Task Continue_WithPostCodeNo_ShouldGotoLocationPage()
    {
        var pom = new IndexPage(Page);
        await pom.Goto();
        await pom.IsAddressNoRadioButton.ClickAsync();
        await pom.ContinueButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync("/floodreport/create/location");
    }

    [Fact]
    public async Task Continue_FromSummary_ShouldGotoSummaryPage()
    {
        var pom = new IndexPage(Page);
        await pom.Goto(fromSummary: true);
        await pom.IsAddressYesRadioButton.ClickAsync();
        await pom.ContinueButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync("/floodreport/create/summary");
    }
}