using System.Security.Claims;
using FloodOnlineReportingTool.Database.Models.Contact;
using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;

namespace FloodOnlineReportingTool.Public.Authentication;

internal static class SubscriptionAccess
{
    internal const string AccountTypeClaim = "fort:account-type";
    internal const string ClaimIssuer = "FloodOnlineReportingTool.Public";
    internal const string LightAccount = "otp";

    internal static bool IsLightAccount(ClaimsPrincipal? user) =>
        user?.Identity?.IsAuthenticated == true &&
        user.HasClaim(claim => claim.Type == AccountTypeClaim && claim.Value == LightAccount && claim.Issuer == ClaimIssuer);

    internal static bool CanManageAdditionalContacts(ClaimsPrincipal? user) =>
        user?.Identity?.IsAuthenticated == true && !IsLightAccount(user);

    internal static bool IsOwnContact(ClaimsPrincipal? user, ContactRecord contact, SubscribeRecord subscription) =>
        !string.IsNullOrWhiteSpace(user.UserId) &&
        string.Equals(contact.ContactUserId, user.UserId, StringComparison.Ordinal) &&
        subscription.ContactRecordId == contact.Id && subscription.IsRecordOwner;
}
