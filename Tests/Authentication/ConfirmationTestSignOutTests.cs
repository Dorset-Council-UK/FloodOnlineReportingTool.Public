using System.Security.Claims;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Endpoints.Account;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Tests.Authentication;

public class ConfirmationTestSignOutTests
{
    [Theory]
    [InlineData(null, OpenIdConnectDefaults.AuthenticationScheme)]
    [InlineData(OtpAuthentication.Scheme, OtpAuthentication.Scheme)]
    public async Task SignOutForConfirmation_UsesProviderAndLocalEncodedDestination(string? signInScheme, string expectedScheme)
    {
        var properties = new AuthenticationProperties();
        if (signInScheme is not null)
        {
            properties.Items[OtpAuthentication.SchemeProperty] = signInScheme;
        }
        var authentication = Substitute.For<IAuthenticationService>();
        authentication.AuthenticateAsync(Arg.Any<HttpContext>(), CookieAuthenticationDefaults.AuthenticationScheme)
            .Returns(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(), properties, CookieAuthenticationDefaults.AuthenticationScheme)));
        await using var services = new ServiceCollection().AddSingleton(authentication).BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.PathBase = "/report-flooding";

        var result = await AccountEndpoints.SignOutForConfirmationTest(context, NullLoggerFactory.Instance, "test&x=1");

        var signOut = Assert.IsType<SignOutHttpResult>(result.Result);
        Assert.Equal([CookieAuthenticationDefaults.AuthenticationScheme, expectedScheme], signOut.AuthenticationSchemes);
        var redirect = new Uri("https://example.com" + signOut.Properties!.RedirectUri);
        Assert.Equal("/report-flooding/floodreport/create/confirmation", redirect.AbsolutePath);
        Assert.Equal("test&x=1", QueryHelpers.ParseQuery(redirect.Query)["reference"].ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public async Task SignOutForConfirmation_RejectsMissingReference(string? reference)
    {
        var result = await AccountEndpoints.SignOutForConfirmationTest(new DefaultHttpContext(), NullLoggerFactory.Instance, reference);
        Assert.IsType<BadRequest>(result.Result);
    }
}
