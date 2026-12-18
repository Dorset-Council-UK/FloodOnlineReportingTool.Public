using Microsoft.Playwright;
using System.Reflection.Metadata.Ecma335;

namespace FloodOnlineReportingTool.Public.Tests.BrowserTests.PageObjects.FloodReport;

public sealed class IndexPage
{
    private readonly IPage _page;
    private readonly ILocator _immediateDangerWarning;
    private readonly ILocator _privacyLink;
    private readonly ILocator _startNowButton;
    private readonly ILocator _contactLocalAuthorityLink;
    private readonly ILocator _callChargesLink;

    public IndexPage(IPage page)
    {
        _page = page;
        _immediateDangerWarning = page.Locator(".govuk-warning-text", new()
        {
            HasText = "in immediate danger",
        });
        _privacyLink = page.GetByRole(AriaRole.Link, new()
        {
            Name = "privacy",
        });
        _startNowButton = page.GetByRole(AriaRole.Button, new()
        {
            Name = "start now",
        });
        _contactLocalAuthorityLink = page.GetByRole(AriaRole.Link, new()
        {
            Name = "contact your local authority",
        });
        _callChargesLink = page.GetByRole(AriaRole.Link, new()
        {
            Name = "call charges",
        });
    }

    public async Task<IndexPage> Goto()
    {
        await _page.GotoAsync("/floodreport");
        await _page.GetByRole(AriaRole.Heading, new()
        {
            Level = 1,
            Name = "Report a flood",
            Exact = true,
        }).WaitForAsync();

        return this;
    }

    public ILocator ImmediateDangerWarning => _immediateDangerWarning;
    public ILocator PrivacyLink => _privacyLink;
    public ILocator StartNowButton => _startNowButton;
    public ILocator ContactLocalAuthorityLink => _contactLocalAuthorityLink;
    public ILocator CallChargesLink => _callChargesLink;

    public async Task<PrivacyPage> ClickPrivacyLink()
    {
        await _privacyLink.ClickAsync();
        return new PrivacyPage(_page);
    }

    public async Task<FloodReport.Create.IndexPage> ClickStartNowButton()
    {
        await _startNowButton.ClickAsync();
        return new FloodReport.Create.IndexPage(_page);
    }
}