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
        await _page.GetByRole(AriaRole.Heading, new()
        {
            Level = 1,
            Name = "View reports",
            Exact = true,
        }).WaitForAsync();

        return this;
    }
}