using FloodOnlineReportingTool.Contracts.Shared;
using FloodOnlineReportingTool.Database.Models;
using FloodOnlineReportingTool.Database.Models.Flood;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Database.Services;
using FloodOnlineReportingTool.GovNotify.Models;
using FloodOnlineReportingTool.GovNotify.Services;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Models.FloodReport.Contact;
using FloodOnlineReportingTool.Public.Models.FloodReport.Contact.Subscribe;
using FloodOnlineReportingTool.Public.Models.Order;
using FloodOnlineReportingTool.Public.Services;
using GdsBlazorComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System.Globalization;
using System.Security.Claims;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Contacts;

public partial class Summary(
    ILogger<Summary> logger,
    IContactRecordRepository contactRepository,
    IFloodReportSourceRepository floodReportSourceRepository,
    ISubscribeRecordRepository subscribeRecordRepository,
    NavigationManager navigationManager,
    SessionStateService scopedSessionStorage,
    IAuthorizationService authorizationService,
    IJSRuntime jsRuntime,
    IGovNotifyClient govNotifyClient,
    IHostEnvironment environment
) : IPageOrder, IAsyncDisposable
{
    private readonly CancellationTokenSource _cts = new();
    private Guid _floodReportSourceId = Guid.Empty;
    private bool _isLoading = true;
    private bool _isAdminView;
    private bool _hasExpiredInvitations;
    private string? _invitationError;
    private readonly List<string> _expiredContactNames = [];
    private ContactModel? _reportOwnerContact;
    private IReadOnlyCollection<ContactModel> _contactModels = [];
    private int _numberOfUnusedRecordTypes;
    private int _additionalContactCount;

    private EditContext _editContext = default!;

    [Parameter]
    public Guid? FloodReportSourceId { get; set; }

    [CascadingParameter]
    public Task<AuthenticationState>? AuthenticationState { get; set; }

    private SubscribeModel Model { get; set; } = default!;

    private ValidationMessageStore _messageStore = default!;

    // Page order properties
    public string Title { get; set; } = ContactPages.Summary.Title;
    public IReadOnlyCollection<GdsBreadcrumb> Breadcrumbs { get; set; } = [
        GeneralPages.Home.ToGdsBreadcrumb(),
        FloodReportPages.Overview.ToGdsBreadcrumb(),
    ];

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _cts.CancelAsync();
            _cts.Dispose();
        }
        catch (Exception)
        {
        }

        GC.SuppressFinalize(this);
    }

    protected override void OnInitialized()
    {
        // Setup model and edit context
        Model ??= new();
        _editContext = new(Model);
        _editContext.SetFieldCssClassProvider(new GdsFieldCssClassProvider());
        _messageStore = new(_editContext);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _floodReportSourceId = FloodReportSourceId ?? await scopedSessionStorage.GetFloodReportSourceId();

            await LoadContactData();

            _isLoading = false;
            StateHasChanged();
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        // This runs every time parameters change OR when navigating back to the page
        if (_floodReportSourceId != Guid.Empty && !_isLoading)
        {
            await LoadContactData();
            StateHasChanged();
        }
    }

    private async Task LoadContactData()
    {
        var user = AuthenticationState is null ? null : (await AuthenticationState).User;
        if (user?.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(user.UserId))
        {
            logger.LogWarning("Subscription summary requires an authenticated owner.");
            navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
            return;
        }

        var allContactRecords = await contactRepository.GetContactsByReport(_floodReportSourceId, _cts.Token);
        var reportOwnerSubscribeRecord = allContactRecords
            .SelectMany(contact => contact.SubscribeRecords.Where(subscription => SubscriptionAccess.IsOwnContact(user, contact, subscription)))
            .FirstOrDefault();
        _isAdminView = false;
        if (reportOwnerSubscribeRecord is null &&
            (await authorizationService.AuthorizeAsync(user, PolicyNames.Admin)).Succeeded &&
            (await authorizationService.AuthorizeAsync(user, PolicyNames.PersonalData)).Succeeded)
        {
            _isAdminView = true;
            _reportOwnerContact = allContactRecords.SelectMany(contact => contact.SubscribeRecords)
                .FirstOrDefault(subscription => subscription.IsRecordOwner)?.ToContactModel();
            _contactModels = [.. allContactRecords.SelectMany(contact => contact.SubscribeRecords)
                .Where(subscription => !subscription.IsRecordOwner).Select(subscription => subscription.ToContactModel())];
            return;
        }

        _reportOwnerContact = reportOwnerSubscribeRecord?.ToContactModel();

        if (_reportOwnerContact is null)
        {
            var sessionReportId = await scopedSessionStorage.GetFloodReportSourceId();
            if (sessionReportId == _floodReportSourceId && !allContactRecords.SelectMany(contact => contact.SubscribeRecords).Any(subscription => subscription.IsRecordOwner))
            {
                navigationManager.NavigateTo(SubscriptionPages.Home.Url);
            }
            else
            {
                logger.LogWarning("User is not the owner of the requested report.");
                navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
            }
            return;
        }

        await scopedSessionStorage.SaveFloodReportSourceId(_floodReportSourceId);

        if (string.IsNullOrWhiteSpace(user.Email) || !reportOwnerSubscribeRecord!.IsEmailVerified ||
            !string.Equals(reportOwnerSubscribeRecord.EmailAddress, user.Email, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogInformation("Owner contact details need to be updated to match the signed-in account.");
            navigationManager.NavigateTo($"{ContactPages.Change.Url}/{reportOwnerSubscribeRecord.Id}");
            return;
        }

        var ownerContact = allContactRecords.First(contact => contact.SubscribeRecords.Any(subscription =>
            SubscriptionAccess.IsOwnContact(user, contact, subscription)));
        var now = DateTimeOffset.UtcNow;
        var expiredInvitations = ownerContact.SubscribeRecords
            .Where(subscription => !subscription.IsRecordOwner && !subscription.IsEmailVerified &&
                subscription.VerificationExpiryUtc is DateTimeOffset expiry && expiry <= now)
            .ToArray();
        var hasMfa = MfaAccess.HasMfa(user);
        _hasExpiredInvitations = expiredInvitations.Length > 0 && !hasMfa;
        if (hasMfa && expiredInvitations.Length > 0)
        {
            foreach (var invitation in expiredInvitations)
            {
                if (await subscribeRecordRepository.DeleteExpiredInvitation(invitation.Id, ownerContact.Id,
                    _floodReportSourceId, user.UserId!, invitation.VerificationExpiryUtc!.Value, _cts.Token))
                {
                    _expiredContactNames.Add(invitation.ContactName);
                }
            }

            allContactRecords = await contactRepository.GetContactsByReport(_floodReportSourceId, _cts.Token);
        }

        var additionalContacts = allContactRecords.SelectMany(contact => contact.SubscribeRecords)
            .Where(subscription => !subscription.IsRecordOwner).ToArray();
        _additionalContactCount = additionalContacts.Length;
        _numberOfUnusedRecordTypes = await contactRepository.CountUnusedRecordTypes(_floodReportSourceId, _cts.Token);
        _contactModels = hasMfa
            ? [.. additionalContacts.Select(subscription => subscription.ToContactModel())]
            : [];
    }

    private async Task CancelInvitationAsync(ContactModel contact)
    {
        _invitationError = null;
        var user = AuthenticationState is null ? null : (await AuthenticationState).User;
        if (!MfaAccess.HasMfa(user) || contact.Id is not Guid subscriptionId)
        {
            logger.LogWarning("User is not permitted to cancel this invitation.");
            navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
            return;
        }

        var contacts = await contactRepository.GetContactsByReport(_floodReportSourceId, _cts.Token);
        var owner = contacts.FirstOrDefault(record => record.SubscribeRecords.Any(subscription =>
            SubscriptionAccess.IsOwnContact(user, record, subscription)) &&
            record.SubscribeRecords.Any(subscription => subscription.Id == subscriptionId && !subscription.IsRecordOwner));
        if (owner is null)
        {
            logger.LogWarning("User attempted to cancel an invitation for a report they do not own.");
            navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
            return;
        }

        if (!await jsRuntime.InvokeAsync<bool>("confirm", _cts.Token, "Cancel this invitation and delete the contact?"))
        {
            return;
        }

        if (!await subscribeRecordRepository.CancelInvitation(subscriptionId, owner.Id, _cts.Token))
        {
            logger.LogWarning("Invitation {SubscriptionId} could not be cancelled because it is no longer pending.", subscriptionId);
            _invitationError = "The invitation could not be cancelled because it is no longer pending. The contact list has been refreshed.";
        }
        await LoadContactData();
    }

    private async Task OnSubmit()
    {
        var user = AuthenticationState is null ? null : (await AuthenticationState).User;
        var hasMfa = MfaAccess.HasMfa(user);
        var userId = user.UserId;
        var contacts = await contactRepository.GetContactsByReport(_floodReportSourceId, _cts.Token);
        var owner = contacts.SelectMany(contact => contact.SubscribeRecords
            .Where(subscription => SubscriptionAccess.IsOwnContact(user, contact, subscription))).FirstOrDefault();
        if (user?.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(userId) || owner is null)
        {
            logger.LogWarning("User attempted to confirm subscriptions for a report they do not own.");
            navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
            return;
        }

        if (string.IsNullOrWhiteSpace(user.Email) || !owner.IsEmailVerified ||
            !string.Equals(owner.EmailAddress, user.Email, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Owner email must match the signed-in account before confirming subscriptions.");
            navigationManager.NavigateTo($"{ContactPages.Change.Url}/{owner.Id}");
            return;
        }

        var enableSubscriptionsResult = hasMfa
            ? await floodReportSourceRepository.EnableContactSubscriptionsForReport(_floodReportSourceId, _cts.Token)
            : await floodReportSourceRepository.EnableOwnContactSubscriptionForReport(_floodReportSourceId, userId!, _cts.Token);

        if (!enableSubscriptionsResult.IsSuccess)
        {
            logger.LogError("Failed to enable contact subscriptions for flood report source {FloodReportSourceId}", _floodReportSourceId);
            foreach (var error in enableSubscriptionsResult.Errors)
            {
                logger.LogError("Enable contact subscriptions error: {Error}", error);
            }
            _messageStore.Add(new FieldIdentifier(Model, nameof(Model.ErrorMessage)), "An error occurred while updating your subscription preferences. Please try again.");
            _editContext.NotifyValidationStateChanged();
            return;
        }

        // Carry on whether this works or not
        try
        {
            FloodReportSource floodReportSource = enableSubscriptionsResult.Value;
            // TODO: move the email logic to the service bus to allow for retries and better handling
            // Send message with the details requesting email to be sent but don't actually send it here
            foreach (var contactRecord in floodReportSource.ContactRecords)
            {
                foreach (var subscriptionRecord in contactRecord.SubscribeRecords)
                {
                    if (!hasMfa && !SubscriptionAccess.IsOwnContact(user, contactRecord, subscriptionRecord))
                    {
                        continue;
                    }

                    if (!subscriptionRecord.IsSubscribed || !subscriptionRecord.IsEmailVerified)
                    {
                        // Don't send email if not subscribed or email not verified
                        continue;
                    }

                    bool canEdit = !string.IsNullOrWhiteSpace(contactRecord.ContactUserId) && subscriptionRecord.IsRecordOwner;

                    var host = environment.IsDevelopment() ? "https://gi-staging.dorsetcouncil.gov.uk/dorsetexplorer" : "https://gi.dorsetcouncil.gov.uk/dorsetexplorer";
                    Uri dorsetExplorerUrl = new(string.Create(CultureInfo.InvariantCulture, $"{host}#map=17/{floodReportSource.EligibilityCheck?.Easting}/{floodReportSource.EligibilityCheck?.Northing}/0/27700"));

                    if (subscriptionRecord.IsRecordOwner)
                    {
                        ReportSubmittedNotification notification = new()
                        {
                            EmailAddress = subscriptionRecord.EmailAddress,
                            FromDevelopment = environment.IsDevelopment(),
                            CanEdit = canEdit,
                            ContactType = subscriptionRecord.ContactType.LabelText(),
                            DisplayName = subscriptionRecord.ContactName,
                            DorsetExplorerUrl = dorsetExplorerUrl,
                            EditUrl = new Uri(new Uri(navigationManager.BaseUri), $"{FloodReportPages.Details.Url}/{Uri.EscapeDataString(floodReportSource.Reference)}"),
                            LocationDescription = floodReportSource.EligibilityCheck?.LocationDesc ?? "",
                            RecordReference = floodReportSource.Reference,
                            ReportDate = floodReportSource.CreatedUtc.GdsReadable(),
                        };
                        await govNotifyClient.SendReportSubmittedNotification(notification);
                    }
                    else
                    {
                        ReportSubmittedCopyNotification notification = new()
                        {
                            EmailAddress = subscriptionRecord.EmailAddress,
                            FromDevelopment = environment.IsDevelopment(),
                            ContactType = subscriptionRecord.ContactType.LabelText(),
                            DisplayName = subscriptionRecord.ContactName,
                            DorsetExplorerUrl = dorsetExplorerUrl,
                            LocationDescription = floodReportSource.EligibilityCheck?.LocationDesc ?? "",
                            RecordReference = floodReportSource.Reference,
                            ReportDate = floodReportSource.CreatedUtc.GdsReadable(),
                        };
                        await govNotifyClient.SendReportSubmittedCopyNotification(notification);
                    }
                }
            }
        } catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send subscription notification emails for flood report source {FloodReportSourceId}", _floodReportSourceId);
        }

        // Navigate back to flood report overview page
        navigationManager.NavigateTo(FloodReportPages.Overview.Url);
    }
}