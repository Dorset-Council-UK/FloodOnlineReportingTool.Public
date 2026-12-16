using FloodOnlineReportingTool.Contracts.Shared;
using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Database.Services;
using FloodOnlineReportingTool.GovNotify.Models;
using FloodOnlineReportingTool.GovNotify.Services;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Models.FloodReport.Contact;
using FloodOnlineReportingTool.Public.Models.Order;
using FloodOnlineReportingTool.Public.Services;
using FloodOnlineReportingTool.Public.Validators.Contacts;
using GdsBlazorComponents;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using System.Security.Claims;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Contacts;

public partial class Change(
    ILogger<Change> logger,
    NavigationManager navigationManager,
    IContactRecordRepository contactRepository,
    ISubscribeRecordRepository subscribeRecordRepository,
    SessionStateService scopedSessionStorage,
    SubscriptionInvitationService invitationService,
    IGovNotifyClient govNotifyClient,
    IHostEnvironment environment
) : IPageOrder, IAsyncDisposable
{

    public string Title { get; set; } = ContactPages.Change.Title;

    public IReadOnlyCollection<GdsBreadcrumb> Breadcrumbs { get; set; } =
    [
        GeneralPages.Home.ToGdsBreadcrumb(),
        FloodReportPages.Overview.ToGdsBreadcrumb(),
        ContactPages.Summary.ToGdsBreadcrumb(),
    ];

    // Parameters

    [Parameter]
    public Guid? ContactId { get; set; }

    [CascadingParameter]
    public Task<AuthenticationState>? AuthenticationState { get; set; }

    [CascadingParameter]
    public EditContext EditContext { get; set; } = default!;

    // Private Fields

    private EditContext _editContext = default!;
    private ValidationMessageStore _messageStore = default!;
    private ContactModel? _contactModel;
    private SubscribeRecord? _subscribeModel;
    private Guid _floodReportSourceId = Guid.Empty;
    private string? _userID;
    private bool _isLoading = true;
    private bool _isDataLoading = true;
    private readonly CancellationTokenSource _cts = new();

    // Public Properties

    public IReadOnlyCollection<ContactRecordType> ContactTypes { get; private set; } = [];

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _cts.CancelAsync();
            _cts.Dispose();
        }
        catch (Exception)
        {
            // Suppressing exception during disposal to prevent issues during component teardown
        }

        GC.SuppressFinalize(this);
    }

    protected override async Task OnInitializedAsync()
    {
        // Setup model and edit context
        _contactModel ??= new ContactModel();
        _editContext = new EditContext(_contactModel);
        _editContext.SetFieldCssClassProvider(new GdsFieldCssClassProvider());
        _messageStore = new ValidationMessageStore(_editContext);

        // Check if user is authenticated and retrieve their user ID from Entra ID claims
        if (AuthenticationState is not null)
        {
            var authState = await AuthenticationState;
            _userID = authState.User.UserId;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            var user = AuthenticationState is null ? null : (await AuthenticationState).User;
            if (user?.Identity?.IsAuthenticated != true)
            {
                logger.LogWarning("Contact editing requires an authenticated user.");
                navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
                return;
            }

            if (ContactId is null)
            {
                logger.LogWarning("ContactId parameter is null, cannot load contact data");
                navigationManager.NavigateTo(ContactPages.Summary.Url);
                return;
            }

            //_contactId = ContactId ?? Guid.Empty;

            // Retrieve the flood report source ID from session storage
            _floodReportSourceId = await scopedSessionStorage.GetFloodReportSourceId();
            var reportOwnerSubscribeRecord = await subscribeRecordRepository.GetReportOwnerContactByReport(_floodReportSourceId, _cts.Token);
            if (reportOwnerSubscribeRecord is null)
            {
                // This is not allowed, setup an owner
                navigationManager.NavigateTo(SubscriptionPages.Home.Url);
                return;
            }

            if (!await EnsureCanEditSubscriptionAsync())
            {
                return;
            }

            // Load the subscription record for the contact
            _subscribeModel = await subscribeRecordRepository.Get(subscriptionId: ContactId.Value, _cts.Token);
            if (_subscribeModel is not null)
            {
                // Map subscription data to contact model for editing
                _contactModel!.EmailAddress = _subscribeModel.EmailAddress;
                _contactModel.IsEmailVerified = _subscribeModel.IsEmailVerified;
                _contactModel.ContactName = _subscribeModel.ContactName;
                _contactModel.ContactType = _subscribeModel.ContactType;
                _contactModel.Id = _subscribeModel.Id;
                _contactModel.IsRecordOwner = _subscribeModel.IsRecordOwner;
                _contactModel.PhoneNumber = _subscribeModel.PhoneNumber;
                _contactModel.ContactUserId = _userID;
                if (_subscribeModel.IsRecordOwner && AuthenticationState is not null)
                {
                    _contactModel.EmailAddress = (await AuthenticationState).User.Email;
                }
            }

            // Load available contact types for the dropdown
            await LoadAvailableContactTypesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error loading contact data");
        }
        finally
        {
            // Update loading states and trigger re-render
            _isDataLoading = false;
            _isLoading = false;
            StateHasChanged();
        }
    }

    // Private Methods

    private async Task<bool> EnsureCanEditSubscriptionAsync()
    {
        var user = AuthenticationState is null ? null : (await AuthenticationState).User;
        var contacts = await contactRepository.GetContactsByReport(_floodReportSourceId, _cts.Token);
        var target = contacts
            .Where(contact => user?.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(user.UserId) &&
                string.Equals(contact.ContactUserId, user.UserId, StringComparison.Ordinal) &&
                contact.SubscribeRecords.Any(subscription => subscription.IsRecordOwner))
            .SelectMany(contact => contact.SubscribeRecords)
            .FirstOrDefault(subscription => subscription.Id == ContactId);
        if (target is null)
        {
            logger.LogWarning("User is not permitted to edit this subscription.");
            navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
            return false;
        }

        if (!target.IsRecordOwner && !MfaAccess.HasMfa(user))
        {
            MfaAccess.RequestStepUp(navigationManager);
            return false;
        }

        if (!target.IsRecordOwner && !target.IsEmailVerified)
        {
            logger.LogInformation("An additional contact awaiting verification cannot be edited.");
            navigationManager.NavigateTo(ContactPages.Summary.Url);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Loads the available contact types that can be selected for this contact.
    /// Excludes types already in use for the current flood report source, except the current contact's type.
    /// </summary>
    /// <remarks>
    /// Design decision: Only one contact of each type is allowed per flood report source.
    /// </remarks>
    private async Task LoadAvailableContactTypesAsync()
    {
        // Get contact types not currently used in this flood report source
        var unusedTypes = await contactRepository.GetUnusedRecordTypes(_floodReportSourceId, _cts.Token);
        var allTypes = Enum.GetValues<ContactRecordType>();
        var availableTypes = new List<ContactRecordType>();

        foreach (var type in allTypes)
        {
            // Include unused types and the current contact's type (to allow changing other fields)
            if (unusedTypes.Contains(type) || type == _contactModel!.ContactType)
            {
                availableTypes.Add(type);
            }
        }

        // Convert to GDS option items for rendering in the form
        ContactTypes = [.. availableTypes];
    }

    /// <remarks>
    /// Design decision: Manual validation is triggered on submit to avoid validation errors
    /// appearing prematurely for unauthenticated users filling out the form.
    /// </remarks>
    private async Task OnSubmit()
    {
        _messageStore.Clear();

        if (!await EnsureCanEditSubscriptionAsync())
        {
            return;
        }

        if (_contactModel is null)
        {
            logger.LogWarning("Contact model is null, cannot submit form");
            return;
        }

        if (_subscribeModel?.IsRecordOwner == true)
        {
            var user = (await AuthenticationState!).User;
            if (string.IsNullOrWhiteSpace(user.Email) || !string.Equals(user.Email, _contactModel.EmailAddress, StringComparison.OrdinalIgnoreCase))
            {
                _messageStore.Add(_editContext.Field(nameof(_contactModel.EmailAddress)), "Use the email address from your sign-in account.");
                _editContext.NotifyValidationStateChanged();
                return;
            }
        }

        // Manual FluentValidation - only runs on submit to avoid premature validation errors
        var validator = new ContactModelValidator();
        var validationResult = await validator.ValidateAsync(_contactModel, _cts.Token);

        if (!validationResult.IsValid)
        {
            // Add FluentValidation errors to EditContext for display in the UI
            foreach (var error in validationResult.Errors)
            {
                var fieldIdentifier = _editContext.Field(error.PropertyName);
                _messageStore.Add(fieldIdentifier, error.ErrorMessage);
            }

            _editContext.NotifyValidationStateChanged();
            StateHasChanged();
            return;
        }

        await UpdateContactAsync();
    }

    private async Task UpdateContactAsync()
    {
        logger.LogDebug("Updating subscription information");

        if (_contactModel is null)
        {
            logger.LogWarning("Contact model is null, cannot update contact");
            return;
        }

        var contactSaved = false;
        try
        {
            SubscribeRecordDto subscribeRecordDto = new()
            {
                PhoneNumber = _contactModel.PhoneNumber,
                EmailAddress = _contactModel.EmailAddress!,
                ContactName = _contactModel.ContactName!,
                ContactType = _contactModel.ContactType!.Value,
                IsRecordOwner = _subscribeModel!.IsRecordOwner,
            };
            var verifiedOwnerEmail = _subscribeModel.IsRecordOwner ? (await AuthenticationState!).User.Email : null;
            var updateResult = await subscribeRecordRepository.Update(_subscribeModel, subscribeRecordDto, verifiedOwnerEmail, _cts.Token);
            if (!updateResult.IsSuccess)
            {
                foreach (var error in updateResult.Errors)
                {
                    logger.LogWarning("Failed to update subscription record ID: {SubscriptionId} Error: {Error}", ContactId, error);
                }
                _messageStore.Add(_editContext.Field(nameof(_contactModel.ContactType)), "The contact could not be updated. Return to the contacts page to check its current status and try again.");
                _editContext.NotifyValidationStateChanged();
                return;
            }

            contactSaved = true;
            logger.LogInformation("Subscription information updated successfully");

            // Handle email verification if the email is not yet verified
            SubscribeRecord updatedSubscription = updateResult.Value;
            if (!updatedSubscription.IsEmailVerified)
            {
                await SendEmailVerificationAsync(updatedSubscription);
            }

            // Navigate back to contacts summary page
            navigationManager.NavigateTo(ContactPages.Summary.Url);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error saving the subscription or sending its invitation. Contact saved: {ContactSaved}", contactSaved);
            _messageStore.Add(_editContext.Field(nameof(_contactModel.ContactType)), contactSaved
                ? "Your changes were saved, but the invitation could not be sent. Return to your contacts, cancel the invitation and add the contact again."
                : "There was a problem updating the subscription information. Please try again. If the problem continues, please report a bug.");
            _editContext.NotifyValidationStateChanged();
        }
    }

    private async Task SendEmailVerificationAsync(SubscribeRecord subscription)
    {
        EmailVerificationLinkNotification notification = new()
        {
            EmailAddress = subscription.EmailAddress,
            FromDevelopment = environment.IsDevelopment(),
            ContactDisplayName = subscription.ContactName,
            RequesterName = (await AuthenticationState!).User.DisplayName,
            VerifyLink = new Uri(invitationService.CreateLink(subscription)),
        };
        await govNotifyClient.SendEmailVerificationLinkNotification(notification);
    }

}
