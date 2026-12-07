using System.Security.Claims;
using FloodOnlineReportingTool.Database.Models.Contact;
using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;
using FloodOnlineReportingTool.Public.Authentication;

namespace Tests.Authentication;

public class SubscriptionAccessTests
{
    [Fact]
    public void LightAccount_CannotManageAdditionalContacts()
    {
        var user = CreateUser("owner", light: true);

        Assert.True(SubscriptionAccess.IsLightAccount(user));
        Assert.False(SubscriptionAccess.CanManageAdditionalContacts(user));
    }

    [Fact]
    public void FullAccount_CanManageAdditionalContacts()
    {
        var user = CreateUser("owner", light: false);

        Assert.False(SubscriptionAccess.IsLightAccount(user));
        Assert.True(SubscriptionAccess.CanManageAdditionalContacts(user));
    }

    [Fact]
    public void AnonymousUser_CannotManageAdditionalContacts()
    {
        Assert.False(SubscriptionAccess.CanManageAdditionalContacts(new ClaimsPrincipal()));
    }

    [Fact]
    public void UntrustedAccountTypeClaim_DoesNotMarkAccountAsOtp()
    {
        var identity = new ClaimsIdentity("test");
        identity.AddClaim(new Claim(SubscriptionAccess.AccountTypeClaim, SubscriptionAccess.LightAccount));

        Assert.False(SubscriptionAccess.IsLightAccount(new ClaimsPrincipal(identity)));
    }

    [Theory]
    [InlineData("owner", true, true)]
    [InlineData("owner", false, false)]
    [InlineData("other", true, false)]
    public void OwnContact_RequiresMatchingUserAndOwnerSubscription(string userId, bool owner, bool expected)
    {
        var contact = new ContactRecord { ContactUserId = "owner" };
        var subscription = new SubscribeRecord { ContactRecordId = contact.Id, IsRecordOwner = owner };

        Assert.Equal(expected, SubscriptionAccess.IsOwnContact(CreateUser(userId, light: true), contact, subscription));
    }

    private static ClaimsPrincipal CreateUser(string userId, bool light)
    {
        var identity = new ClaimsIdentity("test");
        identity.AddClaim(new Claim("http://schemas.microsoft.com/identity/claims/objectidentifier", userId));
        if (light)
        {
            identity.AddClaim(new Claim(SubscriptionAccess.AccountTypeClaim, SubscriptionAccess.LightAccount, ClaimValueTypes.String, SubscriptionAccess.ClaimIssuer));
        }
        return new ClaimsPrincipal(identity);
    }
}
