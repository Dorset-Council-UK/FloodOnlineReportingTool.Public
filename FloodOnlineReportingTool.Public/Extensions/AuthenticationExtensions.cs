using FloodOnlineReportingTool.Database.Services;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Endpoints.Account;
using FloodOnlineReportingTool.Public.Models.Order;
using FloodOnlineReportingTool.Public.Options;
using FloodOnlineReportingTool.Public.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;

namespace Microsoft.AspNetCore.Builder;

internal static class AuthenticationExtensions
{
    /// <summary>
    /// Configures authentication, authorization and policies.
    /// </summary>
    internal static TBuilder AddAuthentication<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        var reportStatusApiSection = builder.Configuration
            .GetRequiredSection(DownstreamAPIOptions.SectionName)
            .GetRequiredSection(DownstreamAPIOptions.ReportStatusApi);

        // Setup Authentication
        builder.Services
            .AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
            .AddMicrosoftIdentityWebApp(builder.Configuration)
            .EnableTokenAcquisitionToCallDownstreamApi()
            .AddDownstreamApi(DownstreamAPIOptions.ReportStatusApi, reportStatusApiSection)
            .AddInMemoryTokenCaches();

        ConfigureOtpAuthentication(builder);

        builder.Services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
        {
            options.AccessDeniedPath = $"/{GeneralPages.AccessDenied.Url}";
            options.ReturnUrlParameter = "redirectUri";
        });

        builder.Services.PostConfigure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
        {
            var validatePrincipal = options.Events.OnValidatePrincipal;
            options.Events.OnValidatePrincipal = async context =>
            {
                await validatePrincipal(context);
                if (context.Principal?.Identity is not System.Security.Claims.ClaimsIdentity identity || !identity.IsAuthenticated)
                {
                    return;
                }

                foreach (var claim in identity.FindAll(SubscriptionAccess.AccountTypeClaim).Where(claim => claim.Issuer == SubscriptionAccess.ClaimIssuer).ToArray())
                {
                    identity.RemoveClaim(claim);
                }

                if (context.Properties.Items.TryGetValue(OtpAuthentication.SchemeProperty, out var scheme) &&
                    string.Equals(scheme, OtpAuthentication.Scheme, StringComparison.Ordinal))
                {
                    identity.AddClaim(new System.Security.Claims.Claim(SubscriptionAccess.AccountTypeClaim, SubscriptionAccess.LightAccount, System.Security.Claims.ClaimValueTypes.String, SubscriptionAccess.ClaimIssuer));
                }
            };
        });

        // Configure all HttpClients to be resilient. For example: Identity Web + DownstreamApi
        builder.Services
            .AddHttpClient(Options.DefaultName)
            .AddStandardResilienceHandler();

        ConfigureResilientOpenIdConnect(builder.Services);

        // Add Blazor cascading authentication state
        builder.Services.AddCascadingAuthenticationState();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<IUserContext, UserContext>();
        builder.Services.AddScoped<CircuitHandler, UserContextCircuitHandler>();

        // Setup Authorization
        builder.Services
            .AddAuthorizationBuilder()
            .AddPolicy(PolicyNames.Reader, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context =>
                    context.User.IsInRole(RoleNames.Reader) ||
                    context.User.IsInRole(RoleNames.Writer) ||
                    context.User.IsInRole(RoleNames.Admin)))
            .AddPolicy(PolicyNames.Writer, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context =>
                    context.User.IsInRole(RoleNames.Writer) ||
                    context.User.IsInRole(RoleNames.Admin)))
            .AddPolicy(PolicyNames.Admin, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(RoleNames.Admin))
            .AddPolicy(PolicyNames.PersonalData, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(RoleNames.PersonalData))
            .SetFallbackPolicy(policy: null); // Anonymous access allowed

        return builder;
    }

    private static void ConfigureOtpAuthentication<TBuilder>(TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.Services
            .AddAuthentication()
            .AddMicrosoftIdentityWebApp(
                builder.Configuration.GetRequiredSection(OtpAuthentication.ConfigurationSection),
                openIdConnectScheme: OtpAuthentication.Scheme,
                cookieScheme: null);

        builder.Services.Configure<OpenIdConnectOptions>(OtpAuthentication.Scheme, options =>
        {
            options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.CallbackPath = OtpAuthentication.CallbackPath;
            options.SignedOutCallbackPath = OtpAuthentication.SignedOutCallbackPath;
            options.RemoteSignOutPath = OtpAuthentication.RemoteSignOutPath;
        });
    }

    /// <summary>
    /// Configure a resilient OpenID Connect authentication handler.
    /// </summary>
    /// <remarks>For example, retrying when .well-known fails to read.</remarks>
    private static void ConfigureResilientOpenIdConnect(IServiceCollection services)
    {
        const string clientName = "OpenIdConnectResilient";

        services
            .AddHttpClient(clientName)
            .AddStandardResilienceHandler();

        foreach (var scheme in new[] { OpenIdConnectDefaults.AuthenticationScheme, OtpAuthentication.Scheme })
        {
            services
                .AddOptions<OpenIdConnectOptions>(scheme)
                .Configure<IHttpClientFactory>((options, httpClientFactory) =>
                {
                    options.Backchannel = httpClientFactory.CreateClient(clientName);
                });
        }
    }

    internal static WebApplication MapAuthenticationEndpoints(this WebApplication app)
    {
        app.MapGet("account/signin", AccountEndpoints.SignIn)
            .WithTags("Account")
            .WithDisplayName("Sign in")
            .WithSummary("Signs the user into the application")
            .AllowAnonymous();

        app.MapGet("account/otp-challenge", AccountEndpoints.SignInOtp)
            .WithTags("Account")
            .WithDisplayName("OTP sign in")
            .WithSummary("Starts sign-in using the OTP identity application.")
            .AllowAnonymous();

        app.MapGet("account/signout", AccountEndpoints.SignOut)
            .WithTags("Account")
            .WithDisplayName("Sign out")
            .WithSummary("Signs the user out of the application.")
            .AllowAnonymous();

        app.MapGet("test/signout-confirmation", AccountEndpoints.SignOutForConfirmationTest)
            .WithTags("Account")
            .WithDisplayName("Sign out for anonymous confirmation test")
            .RequireAuthorization(PolicyNames.Admin);

        app.MapGet("MicrosoftIdentity/Account/Challenge", AccountEndpoints.IdentityChallenge)
            .WithTags("Account")
            .WithDisplayName("Microsoft Identity challenge")
            .WithSummary("Challenge generating a redirect to EntraID to sign in the user.")
            .AllowAnonymous();

        return app;
    }
}
