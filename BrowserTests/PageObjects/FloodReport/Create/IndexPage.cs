using Microsoft.Playwright;

namespace FloodOnlineReportingTool.Public.Tests.BrowserTests.PageObjects.FloodReport.Create;

public sealed class IndexPage
{
    private readonly IPage _page;

    public ILocator BackLink { get; }
    public ILocator ContinueButton { get; }
    public ILocator IsAddressFieldset { get; }
    public ILocator IsAddressHint { get; }
    public ILocator IsAddressErrorMessage { get; }
    public ILocator IsAddressYesRadioButton { get; }
    public ILocator IsAddressNoRadioButton { get; }

    public IndexPage(IPage page)
    {
        _page = page;
        BackLink = page.GetByRole(AriaRole.Link, new() { Name = "Back", Exact = true });
        ContinueButton = page.GetByRole(AriaRole.Button, new() { Name = "Continue" });
        IsAddressFieldset = page.GetByRole(AriaRole.Group, new() { Name = "Are you reporting an address or property?" });
        IsAddressHint = IsAddressFieldset.Locator(".govuk-hint[id='IsAddress-hint']");
        IsAddressErrorMessage = IsAddressFieldset.Locator(".govuk-error-message[id='IsAddress-error']");
        IsAddressYesRadioButton = IsAddressFieldset.GetByRole(AriaRole.Radio, new() { Name = "Yes" });
        IsAddressNoRadioButton = IsAddressFieldset.GetByRole(AriaRole.Radio, new() { Name = "No" });
    }

    public async Task Goto(bool fromSummary = false)
    {
        await _page.GotoAsync(fromSummary
            ? "/floodreport/create?fromSummary=true"
            : "/floodreport/create");
    }
}