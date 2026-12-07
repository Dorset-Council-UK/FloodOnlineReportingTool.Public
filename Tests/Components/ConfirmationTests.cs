using System.Reflection;
using System.Security.Claims;
using FloodOnlineReportingTool.Database.Models.Eligibility;
using FloodOnlineReportingTool.Database.Models.Flood;
using FloodOnlineReportingTool.Database.Options;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Create;
using FloodOnlineReportingTool.Public.Endpoints.Account;
using FloodOnlineReportingTool.Public.Services;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using NSubstitute;

namespace Tests.Components;

public class ConfirmationTests
{
    [Theory]
    [InlineData(false, "account/signin")]
    [InlineData(true, "account/signinotp")]
    public void SignInLinks_ReturnToSubscriptionWithBothParameters(bool otp, string expectedPath)
    {
        var link = otp ? Confirmation.OtpLoginUrl : Confirmation.RegisterLoginUrl;
        var parts = link.Split('?', 2);
        var query = QueryHelpers.ParseQuery(parts[1]);

        Assert.Equal(expectedPath, parts[0]);
        Assert.Equal("floodreport/contacts/subscribe?Me=true&Owns=true", query["redirectUri"].ToString());
    }

    [Fact]
    public async Task SignInEndpoints_UseTheirRespectiveSchemesAndSameSubscriptionDestination()
    {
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
        var context = new DefaultHttpContext();
        context.Request.PathBase = "/report-flooding";
        var standard = await AccountEndpoints.SignIn(options, Confirmation.SubscriptionUrl, null, null);
        var primaryChallenge = Assert.IsType<ChallengeHttpResult>(standard.Result);
        var otpChallenge = AccountEndpoints.SignInOtp(context, NullLoggerFactory.Instance, Confirmation.SubscriptionUrl, null);

        Assert.Contains(OpenIdConnectDefaults.AuthenticationScheme, primaryChallenge.AuthenticationSchemes, StringComparer.Ordinal);
        Assert.Equal([OtpAuthentication.Scheme], otpChallenge.AuthenticationSchemes);
        Assert.Equal("/report-flooding/floodreport/contacts/subscribe?Me=true&Owns=true", primaryChallenge.Properties!.RedirectUri);
        Assert.Equal(primaryChallenge.Properties.RedirectUri, otpChallenge.Properties!.RedirectUri);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AuthenticatedContactOwner_RedirectsAfterSavingReportId(bool isReader)
    {
        var reportId = Guid.NewGuid();
        var eligibility = Substitute.For<IEligibilityCheckRepository>();
        eligibility.ReportedByUser("user-id", "reference", Arg.Any<CancellationToken>())
            .Returns(new EligibilityCheck { FloodReportSource = new FloodReportSource { Id = reportId, StatusId = Guid.NewGuid() } });
        var authorization = Substitute.For<IAuthorizationService>();
        authorization.AuthorizeAsync(Arg.Any<ClaimsPrincipal>(), Arg.Any<object?>(), Arg.Any<string>())
            .Returns(isReader ? AuthorizationResult.Success() : AuthorizationResult.Failed());
        var storage = new SessionStateService(new ProtectedSessionStorage(new MemoryJsRuntime(), new EphemeralDataProtectionProvider()), NullLogger<SessionStateService>.Instance);
        var navigation = new TestNavigationManager();
        var component = new TestConfirmation(eligibility, storage, authorization, navigation)
        {
            AuthenticationState = Task.FromResult(new AuthenticationState(new ClaimsPrincipal(
                new ClaimsIdentity([new Claim("http://schemas.microsoft.com/identity/claims/objectidentifier", "user-id")], "test")))),
        };
        typeof(Confirmation).GetProperty("Reference", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(component, "reference");

        await component.Initialize();
        await component.AfterFirstRender();

        Assert.Equal(reportId, await storage.GetFloodReportSourceId());
        Assert.Equal("https://example.com/report-flooding/floodreport/contacts/subscribe?Me=true&Owns=true", navigation.Uri);
        Assert.True(await storage.GetConfirmationAccessConsumed());
        Assert.False(await storage.GetConfirmationLoginPending());
        await component.DisposeAsync();
    }

    private sealed class TestConfirmation(
        IEligibilityCheckRepository eligibility,
        SessionStateService storage,
        IAuthorizationService authorization,
        NavigationManager navigation)
        : Confirmation(NullLogger<Confirmation>.Instance, eligibility, Substitute.For<IMediaItemRepository>(), storage, authorization, navigation)
    {
        public Task Initialize() => OnInitializedAsync();
        public Task AfterFirstRender() => OnAfterRenderAsync(true);
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("https://example.com/report-flooding/", "https://example.com/report-flooding/");

        protected override void NavigateToCore(string uri, NavigationOptions options) => Uri = ToAbsoluteUri(uri).ToString();
    }

    private sealed class MemoryJsRuntime : IJSRuntime
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            if (string.Equals(identifier, "sessionStorage.setItem", StringComparison.Ordinal))
            {
                _values[(string)args![0]!] = (string)args[1]!;
                return ValueTask.FromResult(default(TValue)!);
            }

            if (string.Equals(identifier, "sessionStorage.getItem", StringComparison.Ordinal))
            {
                return ValueTask.FromResult((TValue)(object)_values[(string)args![0]!]);
            }

            throw new InvalidOperationException($"Unexpected JS call: {identifier}");
        }
    }
}
