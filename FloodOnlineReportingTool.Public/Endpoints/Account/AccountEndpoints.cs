using FloodOnlineReportingTool.Database.Options;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Models.Order;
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

    private static string? NormaliseRedirectUrl(string? redirectUri, Uri baseUri)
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
        Uri uri = new(baseUri, pathWithoutLeadingSlash);
        return RedirectHttpResult.IsLocalUrl(uri.AbsolutePath) ? uri.AbsolutePath : null;
    }

    internal static Results<ChallengeHttpResult, UnauthorizedHttpResult, ForbidHttpResult, BadRequest> SignIn(
        IOptions<GISOptions> options,
        ILoggerFactory loggerFactory,
        string? redirectUri,
        string? loginHint,
        string? domainHint,
        string? prompt
    )
    {
        if (prompt is not null && !string.Equals(prompt, "create", StringComparison.Ordinal))
        {
            loggerFactory.CreateLogger("AccountEndpoints").LogWarning("An unsupported sign-in prompt was requested.");
            return TypedResults.BadRequest();
        }

        var normalisedRedirectUri = NormaliseRedirectUrl(redirectUri, options.Value.BaseUrl);

        var properties = new OpenIdConnectChallengeProperties
        {
            Prompt = prompt,
            RedirectUri = normalisedRedirectUri ?? options.Value.BaseUrl.AbsolutePath,
            Parameters =
            {
                { Constants.LoginHint, loginHint },
                { Constants.DomainHint, domainHint },
            },
        };

        return TypedResults.Challenge(properties, [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]);
    }

    /// <summary>
    /// Legacy login endpoint for SWIM. This endpoint is retained for backward compatibility and should be removed once all clients have migrated to the new login flow.
    /// </summary>
    internal static Results<ChallengeHttpResult, UnauthorizedHttpResult, ForbidHttpResult, BadRequest> LegacyLogin(
        IOptions<GISOptions> options,
        ILoggerFactory loggerFactory,
        string? redirectUri,
        string? loginHint,
        string? domainHint,
        string? prompt
    )
    {
        loggerFactory
            .CreateLogger("AccountEndpoints")
            .LogWarning("Legacy login endpoint accessed. This endpoint is deprecated and should be removed once all clients have migrated to the new login flow.");

        return SignIn(options, loggerFactory, redirectUri, loginHint, domainHint, prompt);
    }

    internal static IResult StepUp(HttpContext context, string? returnUrl)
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
        return TypedResults.Challenge(properties, [OpenIdConnectDefaults.AuthenticationScheme]);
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

    internal static Results<SignOutHttpResult, UnauthorizedHttpResult> SignOut(IOptions<GISOptions> options)
    {
        Uri uri = new(options.Value.BaseUrl, "account/signedout");
        return CreateSignOut(uri.AbsolutePath);
    }

    internal static Results<SignOutHttpResult, BadRequest> SignOutForConfirmationTest(HttpContext context, ILoggerFactory loggerFactory, string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
        {
            loggerFactory.CreateLogger("AccountEndpoints").LogWarning("Test confirmation sign-out requested without a report reference.");
            return TypedResults.BadRequest();
        }

        var destination = QueryHelpers.AddQueryString($"{context.Request.PathBase}/{FloodReportCreatePages.Confirmation.Url}", "reference", reference);
        return CreateSignOut(destination);
    }

    private static SignOutHttpResult CreateSignOut(string redirectUri)
    {
        var properties = new AuthenticationProperties
        {
            RedirectUri = redirectUri,
        };

        return TypedResults.SignOut(properties, [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]);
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

        var oAuthChallengeProperties = new OAuthChallengeProperties(items, parameters);
        if (scope != null)
        {
            oAuthChallengeProperties.Scope = scope.Split(" ");
        }
        oAuthChallengeProperties.RedirectUri = redirectUri;

        return TypedResults.Challenge(oAuthChallengeProperties, [scheme]);
    }
}
