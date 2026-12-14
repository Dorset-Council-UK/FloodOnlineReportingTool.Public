using System.Globalization;
using System.Security.Cryptography;
using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;
using FloodOnlineReportingTool.Public.Models.Order;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;

namespace FloodOnlineReportingTool.Public.Services;

public sealed class SubscriptionInvitationService(IDataProtectionProvider dataProtectionProvider, NavigationManager navigationManager)
{
    private readonly ITimeLimitedDataProtector _protector = dataProtectionProvider
        .CreateProtector("FloodOnlineReportingTool.Public.SubscriptionInvitation.v1")
        .ToTimeLimitedDataProtector();

    public string CreateLink(SubscribeRecord subscription)
    {
        if (subscription.IsRecordOwner || subscription.VerificationCode is null || subscription.VerificationExpiryUtc is null)
        {
            throw new InvalidOperationException("A pending additional-contact verification is required.");
        }

        var payload = string.Create(CultureInfo.InvariantCulture, $"{subscription.Id:D}:{subscription.VerificationCode.Value}");
        var token = _protector.Protect(payload, subscription.VerificationExpiryUtc.Value);
        return QueryHelpers.AddQueryString(navigationManager.ToAbsoluteUri(SubscriptionPages.Verify.Url).AbsoluteUri, "invitation", token);
    }

    public (Guid SubscriptionId, int Code) Read(string token)
    {
        var payload = _protector.Unprotect(token, out _).Split(':');
        if (payload.Length != 2 || !Guid.TryParse(payload[0], out var id) ||
            !int.TryParse(payload[1], NumberStyles.None, CultureInfo.InvariantCulture, out var code))
        {
            throw new CryptographicException("Invalid subscription invitation.");
        }

        return (id, code);
    }
}
