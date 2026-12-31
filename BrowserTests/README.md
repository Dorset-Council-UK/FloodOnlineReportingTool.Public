# Browser tests
This project uses Playwright and xUnit to test the public application in a browser.

## Prerequisites
- .NET 11 SDK
- PowerShell 7+

The tests do not start the application themselves.

The Public URL is currently configured in Tests\BrowserPageTest.cs.

## Setup
To install all Playwright browser binaries into a central location:
- Add this user environment variable `PLAYWRIGHT_BROWSERS_PATH`
- Set it to any path, for example, `C:\Development\playwright-browsers`
- Build the entire solution.
- From the BrowserTests project directory, install the Playwright browsers
```shell
pwsh bin/Debug/net11.0/playwright.ps1 install
```

## Running tests
- Start `FloodOnlineReportingTool.Public` using its https launch profile.
- In Visual Studio, use `Start Without Debugging`
- Use the Test Explorer window
- Run some or all of the tests under BrowserTests

## Structure
- PageObjects are classes that represent the pages of the application.
- Page Object Models contain locators and methods for interacting with the page.
- Tests are small and focused, using the Page Object Models to interact with the application.