using System.Security.Claims;
using Microsoft.AspNetCore.Components;

namespace FloodOnlineReportingTool.Public.Authentication;

internal static class MfaAccess
{
    internal const string AuthenticationContext = "c1";
    internal const string StepUpContextKey = "stepup_acr_values";
    internal const string StepUpClaimsKey = "stepup_claims";
    internal const string StepUpUserKey = "stepup_user";

    internal static bool HasMfa(ClaimsPrincipal? user) =>
        user?.Identity?.IsAuthenticated == true &&
        user.FindAll("acrs").Any(claim => claim.Value
            .Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(AuthenticationContext, StringComparer.OrdinalIgnoreCase));

    internal static string StepUpUrl(NavigationManager navigationManager)
    {
        var returnUrl = new Uri(navigationManager.Uri).PathAndQuery;
        return $"account/step-up?returnUrl={Uri.EscapeDataString(returnUrl)}";
    }

    internal static void RequestStepUp(NavigationManager navigationManager) =>
        navigationManager.NavigateTo(StepUpUrl(navigationManager), forceLoad: true);
}
