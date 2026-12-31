using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;

namespace FloodOnlineReportingTool.Public.Tests.BrowserTests.Tests;

public abstract class BrowserPageTest : PageTest
{
    public override BrowserNewContextOptions ContextOptions()
    {
        return new()
        {
            BaseURL = "https://localhost:7039/",
            ColorScheme = ColorScheme.Dark,
            Locale = "en-GB",
            TimezoneId = "Europe/London",
            StrictSelectors = true,
            Geolocation = new()
            {
                Accuracy = 0,
                Latitude = 50.71f,
                Longitude = -2.44f,
            },
        };
    }
}