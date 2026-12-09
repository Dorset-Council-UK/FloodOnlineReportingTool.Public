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
using System.Security.Claims;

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

        // Identity Web copies cookie builders from these options; their callback path must match too.
        builder.Services.Configure<MicrosoftIdentityOptions>(OtpAuthentication.Scheme, options =>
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
                    var existingRedirect = options.Events.OnRedirectToIdentityProvider;
                    options.Events.OnRedirectToIdentityProvider = async context =>
                    {
                        await existingRedirect(context);
                        if (context.Properties.Items.TryGetValue(MfaAccess.StepUpContextKey, out var acrValues))
                        {
                            context.ProtocolMessage.AcrValues = acrValues;
                        }
                        if (context.Properties.Items.TryGetValue(MfaAccess.StepUpClaimsKey, out var claims))
                        {
                            context.ProtocolMessage.SetParameter("claims", claims);
                        }
                    };
                    var existingTokenValidated = options.Events.OnTokenValidated;
                    options.Events.OnTokenValidated = async context =>
                    {
                        await existingTokenValidated(context);
                        if (context.Properties.Items.TryGetValue(MfaAccess.StepUpUserKey, out var userId) &&
                            !string.Equals(userId, context.Principal?.UserId, StringComparison.Ordinal))
                        {
                            context.Fail("The MFA sign-in must use the same account.");
                        }
                    };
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

        app.MapGet("account/step-up", AccountEndpoints.StepUp)
            .WithTags("Account")
            .WithDisplayName("Verify your identity")
            .RequireAuthorization();

        app.MapGet("account/step-up-complete", AccountEndpoints.StepUpComplete)
            .WithTags("Account")
            .WithDisplayName("Complete identity verification")
            .RequireAuthorization();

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
