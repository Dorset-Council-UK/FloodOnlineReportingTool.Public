using System.Net;
using FloodOnlineReportingTool.Public.Components.Pages.Account;
using FloodOnlineReportingTool.Public.Models.Order;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Tests.Components;

public class SignInOptionsTests
{
    [Fact]
    public async Task Page_RendersBothSignInOptions()
    {
        var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());

        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var result = await renderer.RenderComponentAsync<SignInOptions>();
            return WebUtility.HtmlDecode(result.ToHtmlString());
        });

        Assert.Contains("href=\"account/signin\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"account/signinotp\"", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("account/signin")]
    [InlineData("account/signinotp")]
    public void BuildSignInUrl_PreservesReturnPathAndQuery(string path)
    {
        const string destination = "floodreport/contacts/subscribe?Me=true&Owns=true";

        var link = SignInOptions.BuildSignInUrl(path, destination);
        var parts = link.Split('?', 2);

        Assert.Equal(path, parts[0]);
        Assert.Equal(destination, QueryHelpers.ParseQuery(parts[1])["redirectUri"].ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void BuildSignInUrl_WithoutReturnPath_UsesSignInRoute(string? destination)
    {
        Assert.Equal(AccountPages.SignIn.Url, SignInOptions.BuildSignInUrl(AccountPages.SignIn.Url, destination));
    }

    [Fact]
    public void SignInRedirectUri_DoesNotReturnToChoicePage()
    {
        var navigation = new TestNavigationManager("https://example.com/report-flooding/account/signin-options?redirectUri=floodreport");

        Assert.Equal(string.Empty, navigation.SignInRedirectUri);
    }

    [Theory]
    [InlineData("account/signin")]
    [InlineData("account/signinotp")]
    public void SignInChoice_PreservesHeaderReturnDestination(string signInPath)
    {
        const string destination = "floodreport/contacts/subscribe?Me=true&Owns=true";
        var navigation = new TestNavigationManager($"https://example.com/report-flooding/{destination}");
        var headerUrl = $"{AccountPages.SignInOptions.Url}?redirectUri={navigation.SignInRedirectUri}";
        var redirectUri = QueryHelpers.ParseQuery(headerUrl.Split('?', 2)[1])["redirectUri"].ToString();
        var signInUrl = SignInOptions.BuildSignInUrl(signInPath, redirectUri);

        Assert.Equal(destination, QueryHelpers.ParseQuery(signInUrl.Split('?', 2)[1])["redirectUri"].ToString());
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager(string uri) => Initialize("https://example.com/report-flooding/", uri);
    }
}
