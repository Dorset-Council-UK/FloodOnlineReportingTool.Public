using Microsoft.Playwright;

namespace FloodOnlineReportingTool.Public.Tests.BrowserTests.PageObjects.FloodReport.Create;

public sealed class IndexPage
{
    private readonly IPage _page;
    private readonly ILocator _backLink;
    private readonly ILocator _isAddressFieldset;
    private readonly ILocator _isAddressHint;
    private readonly ILocator _isAddressErrorMessage;
    private readonly ILocator _isAddressYesRadioButton;
    private readonly ILocator _isAddressNoRadioButton;

    // TODO: Add locators

    public IndexPage(IPage page)
    {
        _page = page;
        _backLink = page.GetByRole(AriaRole.Link, new() { Name = "Back" });
        _isAddressFieldset = _page.GetByRole(AriaRole.Group, new() { Name = "Are you reporting an address or property?" });
        _isAddressHint = _isAddressFieldset.Locator(".govuk-hint[id='Model.IsAddress-hint']");
        _isAddressErrorMessage = _isAddressFieldset.Locator(".govuk-error-message[id='Model.IsAddress-error']");
        _isAddressYesRadioButton = _isAddressFieldset.GetByRole(AriaRole.Radio, new() { Name = "Yes" });
        _isAddressNoRadioButton = _isAddressFieldset.GetByRole(AriaRole.Radio, new() { Name = "No" });
    }

    public async Task<IndexPage> Goto()
    {
        await _page.GotoAsync("/floodreport/create");
        return this;
    }

    public ILocator BackLink => _backLink;
    public ILocator IsAddressFieldset => _isAddressFieldset;
    public ILocator IsAddressHint => _isAddressHint;
    public ILocator IsAddressErrorMessage => _isAddressErrorMessage;
    public ILocator IsAddressYesRadioButton => _isAddressYesRadioButton;
    public ILocator IsAddressNoRadioButton => _isAddressNoRadioButton;
}