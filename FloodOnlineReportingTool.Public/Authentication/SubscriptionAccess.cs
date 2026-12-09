using System.Security.Claims;
using FloodOnlineReportingTool.Database.Models.Contact;
using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;

namespace FloodOnlineReportingTool.Public.Authentication;

internal static class SubscriptionAccess
{
    internal static bool CanManageAdditionalContacts(ClaimsPrincipal? user) => MfaAccess.HasMfa(user);

    internal static bool IsOwnContact(ClaimsPrincipal? user, ContactRecord contact, SubscribeRecord subscription) =>
        !string.IsNullOrWhiteSpace(user.UserId) &&
        string.Equals(contact.ContactUserId, user.UserId, StringComparison.Ordinal) &&
        subscription.ContactRecordId == contact.Id && subscription.IsRecordOwner;
}
