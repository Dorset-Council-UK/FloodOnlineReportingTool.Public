using Microsoft.Playwright.Xunit.v3;
using Xunit;

namespace FloodOnlineReportingTool.Public.Tests.BrowserTests.Tests.FloodReport.Create;

public class Index : PageTest
{
    [Fact]
    public async Task Page_HasTitle()
    {
        // Arrange
        var pom = new PageObjects.FloodReport.Create.IndexPage(Page);
        await pom.Goto();
        // Act
        var title = await Page.TitleAsync();
        // Assert
        Assert.Equal("Affected property or location", title);
    }

    [Fact]
    public async Task BackLink_ShouldNavigateToHomePage_WhenNotFromSummary()
    {
        // Arrange
        var pom = new PageObjects.FloodReport.Create.IndexPage(Page);
        await pom.Goto();
        // Act
        await pom.BackLink.ClickAsync();
        // Assert
        await Expect(Page).ToHaveURLAsync("/floodreport");
    }

    [Fact]
    public async Task BackLink_ShouldNavigateToSummaryPage_WhenFromSummary()
    {
        // Arrange
        var pom = new PageObjects.FloodReport.Create.IndexPage(Page);
        await pom.Goto();
        // Act
        await pom.BackLink.ClickAsync();
        // Assert
        await Expect(Page).ToHaveURLAsync("/floodreport/summary");
    }

    [Fact]
    public async Task IsAddressFieldset_ShouldBeVisible()
    {
        // Arrange
        var pom = new PageObjects.FloodReport.Create.IndexPage(Page);
        await pom.Goto();
        // Act
        var isAddressFieldsetVisible = await pom.IsAddressFieldset.IsVisibleAsync();
        // Assert
        Assert.True(isAddressFieldsetVisible);
    }

    [Fact]
    public async Task IsAddressHint_ShouldBeVisible()
    {
        // Arrange
        var pom = new PageObjects.FloodReport.Create.IndexPage(Page);
        await pom.Goto();
        // Act
        var isAddressHintVisible = await pom.IsAddressHint.IsVisibleAsync();
        // Assert
        Assert.True(isAddressHintVisible);
    }

    [Fact]
    public async Task IsAddressErrorMessage_ShouldNotBeVisible()
    {
        // Arrange
        var pom = new PageObjects.FloodReport.Create.IndexPage(Page);
        await pom.Goto();
        // Act
        var isAddressErrorMessageVisible = await pom.IsAddressErrorMessage.IsVisibleAsync();
        // Assert
        Assert.False(isAddressErrorMessageVisible);
    }

    [Fact]
    public async Task IsAddressYesRadioButton_ShouldBeVisible()
    {
        // Arrange
        var pom = new PageObjects.FloodReport.Create.IndexPage(Page);
        await pom.Goto();
        // Act
        var isAddressYesRadioButtonVisible = await pom.IsAddressYesRadioButton.IsVisibleAsync();
        // Assert
        Assert.True(isAddressYesRadioButtonVisible);
    }

    [Fact]
    public async Task IsAddressNoRadioButton_ShouldBeVisible()
    {
        // Arrange
        var pom = new PageObjects.FloodReport.Create.IndexPage(Page);
        await pom.Goto();
        // Act
        var isAddressNoRadioButtonVisible = await pom.IsAddressNoRadioButton.IsVisibleAsync();
        // Assert
        Assert.True(isAddressNoRadioButtonVisible);
    }

    [Fact]
    public async Task IsAddressRadioButtons_ShouldNotBeSelected_WhenPageLoads()
    {
        // Arrange
        var pom = new PageObjects.FloodReport.Create.IndexPage(Page);
        await pom.Goto();
        // Act
        var isAddressYesRadioButtonChecked = await pom.IsAddressYesRadioButton.IsCheckedAsync();
        var isAddressNoRadioButtonChecked = await pom.IsAddressNoRadioButton.IsCheckedAsync();
        // Assert
        Assert.False(isAddressYesRadioButtonChecked);
        Assert.False(isAddressNoRadioButtonChecked);
    }

    [Fact]
    public async Task IsAddressYesRadioButton_ShouldBeSelected_WhenClicked()
    {
        // Arrange
        var pom = new PageObjects.FloodReport.Create.IndexPage(Page);
        await pom.Goto();
        // Act
        await pom.IsAddressYesRadioButton.ClickAsync();
        var isAddressYesRadioButtonChecked = await pom.IsAddressYesRadioButton.IsCheckedAsync();
        var isAddressNoRadioButtonChecked = await pom.IsAddressNoRadioButton.IsCheckedAsync();
        // Assert
        Assert.True(isAddressYesRadioButtonChecked);
        Assert.False(isAddressNoRadioButtonChecked);
    }

    [Fact]
    public async Task IsAddressNoRadioButton_ShouldBeSelected_WhenClicked()
    {
        // Arrange
        var pom = new PageObjects.FloodReport.Create.IndexPage(Page);
        await pom.Goto();
        // Act
        await pom.IsAddressNoRadioButton.ClickAsync();
        var isAddressYesRadioButtonChecked = await pom.IsAddressYesRadioButton.IsCheckedAsync();
        var isAddressNoRadioButtonChecked = await pom.IsAddressNoRadioButton.IsCheckedAsync();
        // Assert
        Assert.False(isAddressYesRadioButtonChecked);
        Assert.True(isAddressNoRadioButtonChecked);
    }
}