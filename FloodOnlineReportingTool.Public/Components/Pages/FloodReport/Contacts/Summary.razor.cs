using FloodOnlineReportingTool.Contracts.Shared;
using FloodOnlineReportingTool.Database.Models;
using FloodOnlineReportingTool.Database.Models.Flood;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Models.FloodReport.Contact;
using FloodOnlineReportingTool.Public.Models.FloodReport.Contact.Subscribe;
using FloodOnlineReportingTool.Public.Models.Order;
using FloodOnlineReportingTool.Public.Services;
using GdsBlazorComponents;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using System.Security.Claims;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Contacts;

public partial class Summary(
    ILogger<Summary> logger,
    IContactRecordRepository contactRepository,
    IFloodReportSourceRepository floodReportSourceRepository,
    ISubscribeRecordRepository subscribeRecordRepository,
    NavigationManager navigationManager,
    SessionStateService scopedSessionStorage,
    IGovNotifyEmailSender govNotifyEmailSender
) : IPageOrder, IAsyncDisposable
{
    private readonly CancellationTokenSource _cts = new();
    private Guid _floodReportSourceId = Guid.Empty;
    private bool _isLoading = true;
    private ContactModel? _reportOwnerContact;
    private IReadOnlyCollection<ContactModel> _contactModels = [];
    private int _numberOfUnusedRecordTypes;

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
        _reportOwnerContact = reportOwnerSubscribeRecord?.ToContactModel();

        if (_reportOwnerContact is null)
        {
            var sessionReportId = await scopedSessionStorage.GetFloodReportSourceId();
            if (sessionReportId == _floodReportSourceId && !allContactRecords.SelectMany(contact => contact.SubscribeRecords).Any(subscription => subscription.IsRecordOwner))
            {
                navigationManager.NavigateTo($"{SubscriptionPages.Home.Url}?Me=true&Owns=true");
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

        if (SubscriptionAccess.IsLightAccount(user))
        {
            _contactModels = [];
            _numberOfUnusedRecordTypes = 0;
            return;
        }

        // Filter out the report owner from the additional contacts list
        _contactModels = [.. allContactRecords
            .SelectMany(cr => cr.SubscribeRecords)
            .Where(sr => !sr.IsRecordOwner)
            .Select(sr => sr.ToContactModel()),
         ];
        _numberOfUnusedRecordTypes = await contactRepository.CountUnusedRecordTypes(_floodReportSourceId, _cts.Token);
    }

    private async Task OnSubmit()
    {
        var user = AuthenticationState is null ? null : (await AuthenticationState).User;
        var isLightAccount = SubscriptionAccess.IsLightAccount(user);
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

        var enableSubscriptionsResult = isLightAccount
            ? await floodReportSourceRepository.EnableOwnContactSubscriptionForReport(_floodReportSourceId, userId!, _cts.Token)
            : await floodReportSourceRepository.EnableContactSubscriptionsForReport(_floodReportSourceId, _cts.Token);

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
                    if (isLightAccount && !SubscriptionAccess.IsOwnContact(user, contactRecord, subscriptionRecord))
                    {
                        continue;
                    }

                    if (!subscriptionRecord.IsSubscribed || !subscriptionRecord.IsEmailVerified)
                    {
                        // Don't send email if not subscribed or email not verified
                        continue;
                    }

                    bool canEdit = !string.IsNullOrWhiteSpace(contactRecord.ContactUserId) && subscriptionRecord.IsRecordOwner;

                    if (subscriptionRecord.IsRecordOwner)
                    {
                        var sentNotification = await govNotifyEmailSender.SendReportSubmittedNotification(
                            subscriptionRecord.IsRecordOwner,
                            canEdit,
                            floodReportSource.Reference,
                            subscriptionRecord.ContactType.LabelText(),
                            subscriptionRecord.ContactName,
                            subscriptionRecord.EmailAddress,
                            floodReportSource.EligibilityCheck?.LocationDesc ?? "",
                            floodReportSource.EligibilityCheck!.Easting,
                            floodReportSource.EligibilityCheck!.Northing,
                            floodReportSource.CreatedUtc
                            );
                    } else
                    {
                        var sentNotification = await govNotifyEmailSender.SendReportSubmittedCopyNotification(
                            floodReportSource.Reference,
                            subscriptionRecord.ContactType.LabelText(),
                            subscriptionRecord.ContactName,
                            subscriptionRecord.EmailAddress,
                            floodReportSource.EligibilityCheck?.LocationDesc ?? "",
                            floodReportSource.EligibilityCheck!.Easting,
                            floodReportSource.EligibilityCheck!.Northing,
                            floodReportSource.CreatedUtc
                            );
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