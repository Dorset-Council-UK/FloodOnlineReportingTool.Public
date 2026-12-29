using Microsoft.Playwright;

namespace FloodOnlineReportingTool.Public.Tests.BrowserTests.PageObjects.FloodReport.Overview;

public sealed class IndexPage
{
    private readonly IPage _page;

    // TODO: Add locators

    public IndexPage(IPage page)
    {
        _page = page;
    }

    public async Task<IndexPage> Goto()
    {
        await _page.GotoAsync("/floodreport/overview");
        return this;
    }
}