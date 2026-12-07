using System.Security.Claims;
using FloodOnlineReportingTool.Database.Options;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Endpoints.Account;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using NSubstitute;

namespace Tests.Authentication;

public class OtpAuthenticationTests
{
    [Fact]
    public async Task Registration_UsesSeparateClientsAndSharedCookie()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["AzureAd:Instance"] = "https://example.ciamlogin.com/",
            ["AzureAd:TenantId"] = "example.onmicrosoft.com",
            ["AzureAd:ClientId"] = "primary-client",
            ["AzureOTP:Instance"] = "https://example.ciamlogin.com/",
            ["AzureOTP:TenantId"] = "example.onmicrosoft.com",
            ["AzureOTP:ClientId"] = "otp-client",
            ["DownstreamApis:ReportStatusApi:BaseUrl"] = "https://example.com/",
        });
        builder.AddAuthentication();
        await using var app = builder.Build();

        var schemes = app.Services.GetRequiredService<IAuthenticationSchemeProvider>();
        var options = app.Services.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>();
        var primary = options.Get(OpenIdConnectDefaults.AuthenticationScheme);
        var otp = options.Get(OtpAuthentication.Scheme);

        Assert.NotNull(await schemes.GetSchemeAsync(CookieAuthenticationDefaults.AuthenticationScheme));
        Assert.Equal("primary-client", primary.ClientId);
        Assert.Equal("otp-client", otp.ClientId);
        Assert.Equal(CookieAuthenticationDefaults.AuthenticationScheme, otp.SignInScheme);
        Assert.NotEqual(primary.CallbackPath, otp.CallbackPath);
        Assert.NotEqual(primary.SignedOutCallbackPath, otp.SignedOutCallbackPath);
        Assert.NotEqual(primary.RemoteSignOutPath, otp.RemoteSignOutPath);
        Assert.Equal(OtpAuthentication.CallbackPath, otp.CallbackPath.Value);
        Assert.Equal(OtpAuthentication.SignedOutCallbackPath, otp.SignedOutCallbackPath.Value);
        Assert.Equal(OtpAuthentication.RemoteSignOutPath, otp.RemoteSignOutPath.Value);
    }

    [Theory]
    [InlineData(OtpAuthentication.Scheme, true)]
    [InlineData(null, false)]
    public async Task CookieValidation_ExposesAccountTypeFromProtectedTicket(string? signInScheme, bool isLightAccount)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["AzureAd:Instance"] = "https://example.ciamlogin.com/",
            ["AzureAd:TenantId"] = "example.onmicrosoft.com",
            ["AzureAd:ClientId"] = "primary-client",
            ["AzureOTP:Instance"] = "https://example.ciamlogin.com/",
            ["AzureOTP:TenantId"] = "example.onmicrosoft.com",
            ["AzureOTP:ClientId"] = "otp-client",
            ["DownstreamApis:ReportStatusApi:BaseUrl"] = "https://example.com/",
        });
        builder.AddAuthentication();
        var existingEventCalled = false;
        builder.Services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
            options.Events.OnValidatePrincipal = _ =>
            {
                existingEventCalled = true;
                return Task.CompletedTask;
            });
        await using var app = builder.Build();
        var options = app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var properties = new AuthenticationProperties();
        if (signInScheme is not null)
        {
            properties.Items[OtpAuthentication.SchemeProperty] = signInScheme;
        }
        var user = new ClaimsPrincipal(new ClaimsIdentity("test"));
        var ticket = new AuthenticationTicket(user, properties, CookieAuthenticationDefaults.AuthenticationScheme);
        await using var scope = app.Services.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Headers.Cookie = $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}";

        var result = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        Assert.True(result.Succeeded);
        Assert.Null(options.EventsType);
        Assert.True(existingEventCalled);
        Assert.Equal(isLightAccount, SubscriptionAccess.IsLightAccount(result.Principal));
    }

    [Fact]
    public async Task SignInOtp_RedirectsToTheOtpClientWithItsCallback()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["AzureOTP:Instance"] = "https://example.ciamlogin.com/",
            ["AzureOTP:TenantId"] = "example.onmicrosoft.com",
            ["AzureOTP:ClientId"] = "otp-client",
            ["DownstreamApis:ReportStatusApi:BaseUrl"] = "https://example.com/",
        });
        builder.AddAuthentication();
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.PostConfigure<OpenIdConnectOptions>(OtpAuthentication.Scheme, options =>
        {
            options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(new OpenIdConnectConfiguration
            {
                AuthorizationEndpoint = "https://example.ciamlogin.com/authorize",
            });
        });
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("app.example.com");
        context.Request.PathBase = "/report-flooding";

        var result = AccountEndpoints.SignInOtp(context, NullLoggerFactory.Instance, "floodreport", "person@example.com");
        await result.ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status302Found, context.Response.StatusCode);
        var location = new Uri(context.Response.Headers.Location.ToString());
        var query = QueryHelpers.ParseQuery(location.Query);
        Assert.Equal("https://example.ciamlogin.com/authorize", location.GetLeftPart(UriPartial.Path));
        Assert.Equal("otp-client", query["client_id"].ToString());
        Assert.Equal("https://app.example.com/report-flooding/signin-oidc-otp", query["redirect_uri"].ToString());
        Assert.Equal("person@example.com", query["login_hint"].ToString());
    }

    [Theory]
    [InlineData(null, "/report-flooding/")]
    [InlineData("floodreport?x=1", "/report-flooding/floodreport?x=1")]
    [InlineData("/report-flooding/floodreport", "/report-flooding/floodreport")]
    [InlineData("https://evil.example/", "/report-flooding/")]
    [InlineData("//evil.example/", "/report-flooding/")]
    [InlineData("/report-flooding/account/signinotp", "/report-flooding/")]
    [InlineData("account/otp-challenge", "/report-flooding/")]
    [InlineData("../account/signinotp", "/report-flooding/")]
    public void SignInOtp_UsesSafeLocalDestination(string? redirectUri, string expected)
    {
        var context = new DefaultHttpContext();
        context.Request.PathBase = "/report-flooding";

        var result = AccountEndpoints.SignInOtp(context, NullLoggerFactory.Instance, redirectUri, "person@example.com");

        Assert.Equal([OtpAuthentication.Scheme], result.AuthenticationSchemes);
        Assert.Equal(expected, result.Properties!.RedirectUri);
        Assert.Equal(OtpAuthentication.Scheme, result.Properties.Items[OtpAuthentication.SchemeProperty]);
        Assert.Equal("person@example.com", result.Properties.Parameters["login_hint"]);
    }

    [Theory]
    [InlineData(OtpAuthentication.Scheme, OtpAuthentication.Scheme)]
    [InlineData(null, OpenIdConnectDefaults.AuthenticationScheme)]
    [InlineData("unexpected", OpenIdConnectDefaults.AuthenticationScheme)]
    public async Task SignOut_UsesTheProviderFromTheCookie(string? signInScheme, string expectedScheme)
    {
        var properties = new AuthenticationProperties();
        if (signInScheme is not null)
        {
            properties.Items[OtpAuthentication.SchemeProperty] = signInScheme;
        }

        var authentication = Substitute.For<IAuthenticationService>();
        authentication.AuthenticateAsync(Arg.Any<HttpContext>(), CookieAuthenticationDefaults.AuthenticationScheme)
            .Returns(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(), properties, CookieAuthenticationDefaults.AuthenticationScheme)));
        var services = new ServiceCollection().AddSingleton(authentication).BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        var options = Options.Create(new GISOptions
        {
            ApiKey = "",
            PathBase = "report-flooding",
            AddressSearchUrl = new Uri("https://example.com"),
            NearestAddressesUrl = new Uri("https://example.com"),
            AccessTokenIssueDurationMonths = 6,
            OSApiKey = "",
            DataRetentionYears = 7,
            WebStatisticsProviderName = "test",
            WebStatisticsProviderUrl = new Uri("https://example.com"),
        });

        var result = await AccountEndpoints.SignOut(context, options);

        var signOut = Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.SignOutHttpResult>(result.Result);
        Assert.Equal([CookieAuthenticationDefaults.AuthenticationScheme, expectedScheme], signOut.AuthenticationSchemes);
        Assert.Equal("/report-flooding/account/signedout", signOut.Properties!.RedirectUri);
        await services.DisposeAsync();
    }
}
