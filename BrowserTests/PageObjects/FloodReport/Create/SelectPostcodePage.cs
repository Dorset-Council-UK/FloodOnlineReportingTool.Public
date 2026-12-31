using Microsoft.Playwright;

namespace FloodOnlineReportingTool.Public.Tests.BrowserTests.PageObjects.FloodReport.Create;

public sealed class SelectPostCodePage
{
    private readonly IPage _page;

    public ILocator BackLink { get; }
    public ILocator ContinueButton { get; }
    public ILocator PostcodeKnownFieldset { get; }
    public ILocator PostcodeKnownHint { get; }
    public ILocator PostcodeKnownErrorMessage { get; }
    public ILocator PostcodeKnownYesRadioButton { get; }
    public ILocator PostcodeKnownNoRadioButton { get; }
    public ILocator PostcodeTextbox { get; }

    public SelectPostCodePage(IPage page)
    {
        _page = page;
        BackLink = page.GetByRole(AriaRole.Link, new() { Name = "Back", Exact = true });
        ContinueButton = page.GetByRole(AriaRole.Button, new() { Name = "Continue" });
        PostcodeKnownFieldset = page.GetByRole(AriaRole.Group, new() { Name = "Do you know the postcode for the property?" });
        PostcodeKnownHint = PostcodeKnownFieldset.Locator(".govuk-hint[id='PostcodeKnown-hint']");
        PostcodeKnownErrorMessage = PostcodeKnownFieldset.Locator(".govuk-error-message[id='PostcodeKnown-error']");
        PostcodeKnownYesRadioButton = PostcodeKnownFieldset.GetByRole(AriaRole.Radio, new() { Name = "Yes" });
        PostcodeKnownNoRadioButton = PostcodeKnownFieldset.GetByRole(AriaRole.Radio, new() { Name = "No" });
        PostcodeTextbox = page.GetByRole(AriaRole.Textbox, new() { Name = "Postcode" });
    }

    public async Task Goto(bool fromSummary = false)
    {
        await _page.GotoAsync(fromSummary
            ? "/floodreport/create/postcode?fromSummary=true"
            : "/floodreport/create/postcode");
    }
}