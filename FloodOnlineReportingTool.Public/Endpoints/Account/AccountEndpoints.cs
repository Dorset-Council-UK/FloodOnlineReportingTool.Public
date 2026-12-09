using FloodOnlineReportingTool.Database.Options;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Models.Order;
using FloodOnlineReportingTool.Public.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;
using System.Security.Claims;

namespace FloodOnlineReportingTool.Public.Endpoints.Account;

internal static class AccountEndpoints
{
    /// <summary>
    /// Determines whether the specified path represents an authentication-related flow.
    /// </summary>
    /// <remarks>The method checks for common authentication-related path prefixes, including 'signin', 'signout', 'signedout', and their 'account/' variants.</remarks>
    /// <returns>true if the path starts with a recognized authentication flow segment; otherwise, false.</returns>
    private static bool IsAuthenticationFlowPath(ReadOnlySpan<char> relativePath)
    {
        foreach (var authPath in AuthenticationFlow.AuthPaths)
        {
            if (relativePath.StartsWith(authPath, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string? NormaliseRedirectUrl(string? redirectUri, string pathBase)
    {
        if (string.IsNullOrWhiteSpace(redirectUri))
        {
            return null;
        }

        // Don't redirect to authentication-related paths to avoid loops
        if (IsAuthenticationFlowPath(redirectUri))
        {
            return null;
        }

        if (RedirectHttpResult.IsLocalUrl(redirectUri))
        {
            return redirectUri;
        }

        // Convert relative to absolute by prepending /
        var pathWithoutLeadingSlash = redirectUri.TrimStart('/');
        var absolutePath = $"/{pathBase}/{pathWithoutLeadingSlash}";
        return RedirectHttpResult.IsLocalUrl(absolutePath) ? absolutePath : null;
    }

    internal static async Task<Results<ChallengeHttpResult, UnauthorizedHttpResult, ForbidHttpResult>> SignIn(
        IOptions<GISOptions> options,
        string? redirectUri,
        string? loginHint,
        string? domainHint
    )
    {
        await Task.CompletedTask;

        var normalisedRedirectUri = NormaliseRedirectUrl(redirectUri, options.Value.PathBase);

        var properties = new AuthenticationProperties
        {
            RedirectUri = normalisedRedirectUri ?? $"/{options.Value.PathBase}",
            Parameters =
            {
                { Constants.LoginHint, loginHint },
                { Constants.DomainHint, domainHint },
            },
        };

        return TypedResults.Challenge(properties, [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]);
    }

    internal static ChallengeHttpResult SignInOtp(HttpContext context, ILoggerFactory loggerFactory, string? redirectUri, string? loginHint)
    {
        var pathBase = context.Request.PathBase;
        var destination = pathBase.Add("/").Value!;
        var validDestination = false;

        if (!string.IsNullOrWhiteSpace(redirectUri) &&
            !redirectUri.Contains('\\') &&
            !redirectUri.Split('?', '#')[0].Split('/').Any(segment => segment is "." or "..") &&
            (redirectUri.StartsWith('/') || !Uri.TryCreate(redirectUri, UriKind.Absolute, out _)))
        {
            var candidate = redirectUri.StartsWith('/') ? redirectUri : $"{pathBase}/{redirectUri}";
            if (RedirectHttpResult.IsLocalUrl(candidate))
            {
                var path = new PathString(candidate.Split('?', '#')[0]);
                if (pathBase.HasValue && path.StartsWithSegments(pathBase, StringComparison.OrdinalIgnoreCase, out var remainingPath))
                {
                    path = remainingPath;
                }

                if (!IsAuthenticationFlowPath(path.Value.AsSpan()))
                {
                    destination = candidate;
                    validDestination = true;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(redirectUri) && !validDestination)
        {
            loggerFactory.CreateLogger("AccountEndpoints").LogWarning("Rejected an invalid OTP sign-in redirect URI.");
        }

        var properties = new AuthenticationProperties
        {
            RedirectUri = destination,
            Items = { [OtpAuthentication.SchemeProperty] = OtpAuthentication.Scheme },
            Parameters = { [Constants.LoginHint] = loginHint },
        };

        return TypedResults.Challenge(properties, [OtpAuthentication.Scheme]);
    }

    internal static async Task<IResult> StepUp(HttpContext context, string? returnUrl)
    {
        var destination = LocalStepUpDestination(context, returnUrl);
        if (MfaAccess.HasMfa(context.User))
        {
            return TypedResults.LocalRedirect(destination);
        }

        var userId = context.User.UserId;
        if (string.IsNullOrWhiteSpace(userId))
        {
            return TypedResults.Forbid();
        }

        var ticket = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        var scheme = ticket.Properties?.Items.TryGetValue(OtpAuthentication.SchemeProperty, out var signInScheme) == true &&
            string.Equals(signInScheme, OtpAuthentication.Scheme, StringComparison.Ordinal)
            ? OtpAuthentication.Scheme
            : OpenIdConnectDefaults.AuthenticationScheme;
        var properties = new AuthenticationProperties
        {
            RedirectUri = QueryHelpers.AddQueryString(context.Request.PathBase.Add("/account/step-up-complete").Value!, "returnUrl", destination),
            Items =
            {
                [MfaAccess.StepUpContextKey] = MfaAccess.AuthenticationContext,
                [MfaAccess.StepUpClaimsKey] = System.Text.Json.JsonSerializer.Serialize(new { id_token = new { acrs = new { essential = true, value = MfaAccess.AuthenticationContext } } }),
                [MfaAccess.StepUpUserKey] = userId,
            },
        };
        if (scheme == OtpAuthentication.Scheme)
        {
            properties.Items[OtpAuthentication.SchemeProperty] = scheme;
        }

        return TypedResults.Challenge(properties, [scheme]);
    }

    internal static IResult StepUpComplete(HttpContext context, ILoggerFactory loggerFactory, string? returnUrl)
    {
        if (!MfaAccess.HasMfa(context.User))
        {
            loggerFactory.CreateLogger("AccountEndpoints").LogWarning("The identity provider did not return the required MFA authentication context.");
            return TypedResults.LocalRedirect(context.Request.PathBase.Add($"/{GeneralPages.AccessDenied.Url}").Value!);
        }

        return TypedResults.LocalRedirect(LocalStepUpDestination(context, returnUrl));
    }

    private static string LocalStepUpDestination(HttpContext context, string? returnUrl)
    {
        var pathBase = context.Request.PathBase;
        if (!string.IsNullOrWhiteSpace(returnUrl) && RedirectHttpResult.IsLocalUrl(returnUrl) &&
            !returnUrl.Contains('\\') &&
            !returnUrl.Split('?', '#')[0].Split('/').Any(segment => segment is "." or ".."))
        {
            var path = new PathString(returnUrl.Split('?', '#')[0]);
            if ((!pathBase.HasValue || path.StartsWithSegments(pathBase, StringComparison.OrdinalIgnoreCase, out path)) &&
                !IsAuthenticationFlowPath(path.Value.AsSpan()))
            {
                return returnUrl;
            }
        }

        return pathBase.Add("/").Value!;
    }

    internal static async Task<Results<SignOutHttpResult, UnauthorizedHttpResult>> SignOut(HttpContext context, IOptions<GISOptions> options)
    {
        return await CreateSignOut(context, $"/{options.Value.PathBase}/account/signedout");
    }

    internal static async Task<Results<SignOutHttpResult, BadRequest>> SignOutForConfirmationTest(HttpContext context, ILoggerFactory loggerFactory, string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
        {
            loggerFactory.CreateLogger("AccountEndpoints").LogWarning("Test confirmation sign-out requested without a report reference.");
            return TypedResults.BadRequest();
        }

        var destination = QueryHelpers.AddQueryString($"{context.Request.PathBase}/{FloodReportCreatePages.Confirmation.Url}", "reference", reference);
        return await CreateSignOut(context, destination);
    }

    private static async Task<SignOutHttpResult> CreateSignOut(HttpContext context, string redirectUri)
    {
        var ticket = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        var scheme = ticket.Properties?.Items.TryGetValue(OtpAuthentication.SchemeProperty, out var signInScheme) == true &&
            string.Equals(signInScheme, OtpAuthentication.Scheme, StringComparison.Ordinal)
            ? OtpAuthentication.Scheme
            : OpenIdConnectDefaults.AuthenticationScheme;

        var properties = new AuthenticationProperties
        {
            RedirectUri = redirectUri,
        };

        return TypedResults.SignOut(properties, [CookieAuthenticationDefaults.AuthenticationScheme, scheme]);
    }

    internal static Results<ChallengeHttpResult, UnauthorizedHttpResult, ForbidHttpResult> IdentityChallenge(
        string? redirectUri,
        string? scope,
        string? loginHint,
        string? domainHint,
        string? claims,
        string? policy,
        string? scheme
    ) {
        scheme ??= OpenIdConnectDefaults.AuthenticationScheme;

        Dictionary<string, string?> items = new(StringComparer.Ordinal)
        {
            { Constants.Claims, claims },
            { Constants.Policy, policy },
        };
        Dictionary<string, object?> parameters = new(StringComparer.Ordinal)
        {
            { Constants.LoginHint, loginHint },
            { Constants.DomainHint, domainHint },
        };

        if (string.Equals(scheme, OtpAuthentication.Scheme, StringComparison.Ordinal))
        {
            items[OtpAuthentication.SchemeProperty] = OtpAuthentication.Scheme;
        }

        var oAuthChallengeProperties = new OAuthChallengeProperties(items, parameters);
        if (scope != null)
        {
            oAuthChallengeProperties.Scope = scope.Split(" ");
        }
        oAuthChallengeProperties.RedirectUri = redirectUri;

        return TypedResults.Challenge(oAuthChallengeProperties, [scheme]);
    }
}
