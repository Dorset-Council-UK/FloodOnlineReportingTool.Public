using FloodOnlineReportingTool.Public.Tests.BrowserTests.PageObjects.FloodReport.Create;
using System.Text.RegularExpressions;
using Xunit;

namespace FloodOnlineReportingTool.Public.Tests.BrowserTests.Tests.FloodReport.Create;

public partial class SelectPostCode : BrowserPageTest
{
    [GeneratedRegex(@"[a-z]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 500)]
    private static partial Regex RegexAnyText { get; }

    [Fact]
    public async Task Page_HasTitle()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await Expect(Page).ToHaveTitleAsync("Find postcode");
    }

    [Fact]
    public async Task BackLink_ShouldNavigateToCreateIndexPage_WhenNotFromSummary()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await pom.BackLink.ClickAsync();
        await Expect(Page).ToHaveURLAsync("/floodreport/create");
    }

    [Fact]
    public async Task BackLink_ShouldNavigateToSummaryPage_WhenFromSummary()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto(fromSummary: true);
        await pom.BackLink.ClickAsync();
        await Expect(Page).ToHaveURLAsync("/floodreport/create/summary");
    }

    [Fact]
    public async Task PostcodeKnownFieldset_ShouldBeVisible()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await Expect(pom.PostcodeKnownFieldset).ToBeVisibleAsync();
    }

    [Fact]
    public async Task PostcodeKnownHint_ShouldBeVisible()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await Expect(pom.PostcodeKnownHint).ToBeVisibleAsync();
        await Expect(pom.PostcodeKnownHint).ToHaveTextAsync(RegexAnyText);
    }

    [Fact]
    public async Task PostcodeKnownErrorMessage_ShouldNotBeVisible()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await Expect(pom.PostcodeKnownErrorMessage).Not.ToBeVisibleAsync();
    }

    [Fact]
    public async Task PostcodeKnownYesRadioButton_ShouldBeVisible()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await Expect(pom.PostcodeKnownYesRadioButton).ToBeVisibleAsync();
    }

    [Fact]
    public async Task PostcodeKnownNoRadioButton_ShouldBeVisible()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await Expect(pom.PostcodeKnownNoRadioButton).ToBeVisibleAsync();
    }

    [Fact]
    public async Task PostcodeKnownRadioButtons_ShouldNotBeSelected_WhenPageLoads()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await Expect(pom.PostcodeKnownYesRadioButton).Not.ToBeCheckedAsync();
        await Expect(pom.PostcodeKnownNoRadioButton).Not.ToBeCheckedAsync();
    }

    [Fact]
    public async Task PostcodeKnownYesRadioButton_ShouldBeSelected_WhenClicked()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await pom.PostcodeKnownYesRadioButton.ClickAsync();
        await Expect(pom.PostcodeKnownYesRadioButton).ToBeCheckedAsync();
        await Expect(pom.PostcodeKnownNoRadioButton).Not.ToBeCheckedAsync();
    }

    [Fact]
    public async Task PostcodeTextbox_ShouldBeVisible_WhenPostcodeKnownYesSelected()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await pom.PostcodeKnownYesRadioButton.ClickAsync();
        await Expect(pom.PostcodeTextbox).ToBeVisibleAsync();
    }

    [Fact]
    public async Task PostcodeTextbox_ShouldNotBeVisible_WhenPostcodeKnownNoSelected()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await pom.PostcodeKnownNoRadioButton.ClickAsync();
        await Expect(pom.PostcodeTextbox).Not.ToBeVisibleAsync();
    }

    [Fact]
    public async Task PostcodeTextbox_ShouldNotBeVisble_WhenPageLoads()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await Expect(pom.PostcodeTextbox).Not.ToBeVisibleAsync();
    }

    [Fact]
    public async Task PostcodeKnownNoRadioButton_ShouldBeSelected_WhenClicked()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await pom.PostcodeKnownNoRadioButton.ClickAsync();
        await Expect(pom.PostcodeKnownYesRadioButton).Not.ToBeCheckedAsync();
        await Expect(pom.PostcodeKnownNoRadioButton).ToBeCheckedAsync();
    }

    [Fact]
    public async Task ErrorMessage_ShouldBeVisible_WhenContinuingAndNothingSelected()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await pom.ContinueButton.ClickAsync();
        await Expect(pom.PostcodeKnownErrorMessage).ToBeVisibleAsync();
        await Expect(pom.PostcodeKnownErrorMessage).ToHaveTextAsync(RegexAnyText);
    }

    [Fact]
    public async Task ContinueButton_ShouldBeVisible()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await Expect(pom.ContinueButton).ToBeVisibleAsync();
        await Expect(pom.ContinueButton).ToHaveTextAsync("Continue");
    }

    [Fact]
    public async Task Continue_WithPostcodeKnownYes_ShouldGotoAddressPage()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await pom.PostcodeKnownYesRadioButton.ClickAsync();
        await pom.PostcodeTextbox.FillAsync("AB12 3CD");
        await pom.ContinueButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync("/floodreport/create/address");
    }

    [Fact]
    public async Task Continue_WithPostcodeKnownNo_ShouldGotoLocationPage()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto();
        await pom.PostcodeKnownNoRadioButton.ClickAsync();
        await pom.ContinueButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync("/floodreport/create/location");
    }

    [Fact]
    public async Task Continue_FromSummary_ShouldGotoSummaryPage()
    {
        var pom = new SelectPostCodePage(Page);
        await pom.Goto(fromSummary: true);
        await pom.PostcodeKnownNoRadioButton.ClickAsync();
        await pom.ContinueButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync("/floodreport/create/summary");
    }
}