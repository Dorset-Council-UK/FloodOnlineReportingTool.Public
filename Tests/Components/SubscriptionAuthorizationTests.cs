using System.Reflection;
using System.Security.Claims;
using FloodOnlineReportingTool.Database.Models.Contact;
using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;
using FloodOnlineReportingTool.Database.Models.Eligibility;
using FloodOnlineReportingTool.Database.Models.Flood;
using FloodOnlineReportingTool.Database.Models.ResultModels;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Contacts;
using FloodOnlineReportingTool.Public.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using NSubstitute;

namespace Tests.Components;

public class SubscriptionAuthorizationTests
{
    [Fact]
    public async Task Create_DirectOtpNavigationAndSubmissionAreDenied()
    {
        var navigation = new TestNavigationManager();
        var subscriptions = Substitute.For<ISubscribeRecordRepository>();
        var component = new TestCreate(navigation, subscriptions)
        {
            AuthenticationState = Task.FromResult(new AuthenticationState(CreateUser("owner", light: true))),
        };
        await component.Initialize();

        await component.AfterFirstRender();
        Assert.EndsWith("/access-denied", navigation.Uri, StringComparison.OrdinalIgnoreCase);

        await (Task)typeof(Create).GetMethod("OnSubmit", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(component, null)!;
        await subscriptions.DidNotReceiveWithAnyArgs().Create(default, default!, default, default, TestContext.Current.CancellationToken);
        await component.DisposeAsync();
    }

    [Theory]
    [InlineData(true, true, "owner", true)]
    [InlineData(true, false, "owner", false)]
    [InlineData(false, false, "owner", true)]
    [InlineData(false, true, "other", false)]
    public async Task Change_AuthorizesOnlyPermittedSubscriptions(bool light, bool targetOwner, string userId, bool expected)
    {
        var reportId = Guid.NewGuid();
        var contact = new ContactRecord { ContactUserId = "owner" };
        var owner = new SubscribeRecord { ContactRecordId = contact.Id, IsRecordOwner = true };
        var extra = new SubscribeRecord { ContactRecordId = contact.Id, IsRecordOwner = false };
        contact.SubscribeRecords.Add(owner);
        contact.SubscribeRecords.Add(extra);
        var contacts = Substitute.For<IContactRecordRepository>();
        contacts.GetContactsByReport(reportId, Arg.Any<CancellationToken>()).Returns(new[] { contact });
        var component = new Change(NullLogger<Change>.Instance, new TestNavigationManager(), contacts,
            Substitute.For<ISubscribeRecordRepository>(), CreateStorage(), Substitute.For<IGovNotifyEmailSender>())
        {
            AuthenticationState = Task.FromResult(new AuthenticationState(CreateUser(userId, light))),
        };
        typeof(Change).GetProperty(nameof(Change.ContactId))!.SetValue(component, targetOwner ? owner.Id : extra.Id);
        typeof(Change).GetField("_floodReportSourceId", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(component, reportId);

        var result = (Task<bool>)typeof(Change).GetMethod("CanEditSubscriptionAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(component, null)!;

        Assert.Equal(expected, await result);
        await component.DisposeAsync();
    }

    [Theory]
    [InlineData("owner", true)]
    [InlineData("other", false)]
    public async Task Summary_OtpConfirmationOnlyEnablesAndNotifiesItsOwner(string userId, bool authorized)
    {
        var reportId = Guid.NewGuid();
        var contact = new ContactRecord { ContactUserId = "owner" };
        var owner = new SubscribeRecord { ContactRecordId = contact.Id, IsRecordOwner = true, IsSubscribed = true, IsEmailVerified = true, EmailAddress = "owner@example.com" };
        var extra = new SubscribeRecord { ContactRecordId = contact.Id, IsSubscribed = true, IsEmailVerified = true, EmailAddress = "extra@example.com" };
        contact.SubscribeRecords.Add(owner);
        contact.SubscribeRecords.Add(extra);
        var report = new FloodReportSource { Id = reportId, StatusId = Guid.NewGuid(), EligibilityCheck = new EligibilityCheck(), ContactRecords = [contact] };
        var contacts = Substitute.For<IContactRecordRepository>();
        contacts.GetContactsByReport(reportId, Arg.Any<CancellationToken>()).Returns(new[] { contact });
        var reports = Substitute.For<IFloodReportSourceRepository>();
        reports.EnableOwnContactSubscriptionForReport(reportId, "owner", Arg.Any<CancellationToken>())
            .Returns(new Result<FloodReportSource>(true, report, []));
        var emails = Substitute.For<IGovNotifyEmailSender>();
        var navigation = new TestNavigationManager();
        var component = new Summary(NullLogger<Summary>.Instance, contacts, reports, Substitute.For<ISubscribeRecordRepository>(), navigation, CreateStorage(), emails)
        {
            AuthenticationState = Task.FromResult(new AuthenticationState(CreateUser(userId, light: true))),
        };
        typeof(Summary).GetField("_floodReportSourceId", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(component, reportId);

        await (Task)typeof(Summary).GetMethod("OnSubmit", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(component, null)!;

        if (authorized)
        {
            await reports.Received(1).EnableOwnContactSubscriptionForReport(reportId, "owner", Arg.Any<CancellationToken>());
            await emails.ReceivedWithAnyArgs(1).SendReportSubmittedNotification(default, default, default!, default!, default!, default!, default!, default, default, default);
        }
        else
        {
            await reports.DidNotReceiveWithAnyArgs().EnableOwnContactSubscriptionForReport(default, default!, TestContext.Current.CancellationToken);
            Assert.EndsWith("/access-denied", navigation.Uri, StringComparison.OrdinalIgnoreCase);
        }
        await reports.DidNotReceiveWithAnyArgs().EnableContactSubscriptionsForReport(default, TestContext.Current.CancellationToken);
        await emails.DidNotReceiveWithAnyArgs().SendReportSubmittedCopyNotification(default!, default!, default!, default!, default!, default, default, default);
        await component.DisposeAsync();
    }

    private static ClaimsPrincipal CreateUser(string id, bool light)
    {
        var identity = new ClaimsIdentity("test");
        identity.AddClaim(new Claim("http://schemas.microsoft.com/identity/claims/objectidentifier", id));
        identity.AddClaim(new Claim(ClaimTypes.Email, "owner@example.com"));
        if (light)
        {
            identity.AddClaim(new Claim(SubscriptionAccess.AccountTypeClaim, SubscriptionAccess.LightAccount, ClaimValueTypes.String, SubscriptionAccess.ClaimIssuer));
        }
        return new ClaimsPrincipal(identity);
    }

    private static SessionStateService CreateStorage() => new(
        new ProtectedSessionStorage(Substitute.For<IJSRuntime>(), new EphemeralDataProtectionProvider()),
        NullLogger<SessionStateService>.Instance);

    private sealed class TestCreate(NavigationManager navigation, ISubscribeRecordRepository subscriptions)
        : Create(NullLogger<Create>.Instance, navigation, Substitute.For<IContactRecordRepository>(), subscriptions,
            CreateStorage(), Substitute.For<IGovNotifyEmailSender>())
    {
        public Task Initialize() => OnInitializedAsync();
        public Task AfterFirstRender() => OnAfterRenderAsync(true);
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("https://example.com/", "https://example.com/");
        protected override void NavigateToCore(string uri, NavigationOptions options) => Uri = ToAbsoluteUri(uri).ToString();
    }
}
