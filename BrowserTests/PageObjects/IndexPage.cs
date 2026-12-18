using Microsoft.Playwright;

namespace FloodOnlineReportingTool.Public.Tests.BrowserTests.PageObjects;

public sealed class IndexPage
{
    private readonly IPage _page;
    private readonly ILocator _startNewFloodReportButton;
    private readonly ILocator _manageExistingReportButton;

    public IndexPage(IPage page)
    {
        _page = page;
        _startNewFloodReportButton = page.GetByRole(AriaRole.Button, new()
        {
            Name = "start a new flood report",
        });
        _manageExistingReportButton = page.GetByRole(AriaRole.Button, new()
        {
            Name = "manage an existing report",
        });
    }

    public async Task<IndexPage> Goto()
    {
        await _page.GotoAsync("/");
        await _page.GetByRole(AriaRole.Heading, new()
        {
            Level = 1,
            Name = "Flood Online Reporting Tool",
            Exact = true,
        }).WaitForAsync();

        return this;
    }

    public ILocator StartNewFloodReportButton => _startNewFloodReportButton;
    public ILocator ManageExistingReportButton => _manageExistingReportButton;

    public async Task<FloodReport.IndexPage> ClickStartNewFloodReportButton()
    {
        await _startNewFloodReportButton.ClickAsync();
        return new FloodReport.IndexPage(_page);
    }

    public async Task<FloodReport.Overview.IndexPage> ClickManageExistingReportButton()
    {
        await _manageExistingReportButton.ClickAsync();
        return new FloodReport.Overview.IndexPage(_page);
    }
}