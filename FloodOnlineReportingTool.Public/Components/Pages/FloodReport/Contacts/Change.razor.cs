using FloodOnlineReportingTool.Contracts.Shared;
using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;
using FloodOnlineReportingTool.Database.Repositories;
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
    IGovNotifyEmailSender govNotifyEmailSender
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
            if (!MfaAccess.HasMfa(user))
            {
                MfaAccess.RequestStepUp(navigationManager);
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
                navigationManager.NavigateTo($"{SubscriptionPages.Home.Url}?Owns=true");
                return;
            }

            if (!await CanEditSubscriptionAsync())
            {
                logger.LogWarning("User is not permitted to edit this subscription.");
                navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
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

    private async Task<bool> CanEditSubscriptionAsync()
    {
        var user = AuthenticationState is null ? null : (await AuthenticationState).User;
        if (!MfaAccess.HasMfa(user) || ContactId is null)
        {
            return false;
        }

        var contacts = await contactRepository.GetContactsByReport(_floodReportSourceId, _cts.Token);
        return contacts.Any(contact => !string.IsNullOrWhiteSpace(user.UserId) &&
            string.Equals(contact.ContactUserId, user.UserId, StringComparison.Ordinal) &&
            contact.SubscribeRecords.Any(subscription => subscription.IsRecordOwner) &&
            contact.SubscribeRecords.Any(subscription => subscription.Id == ContactId));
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

        if (!await CanEditSubscriptionAsync())
        {
            logger.LogWarning("User attempted to update a subscription without permission.");
            navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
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
            var updateResult = await subscribeRecordRepository.Update(subscribeRecordId: ContactId!.Value, subscribeRecordDto, verifiedOwnerEmail, _cts.Token);
            if (!updateResult.IsSuccess)
            {
                foreach (var error in updateResult.Errors)
                {
                    logger.LogError("Failed to update subscription record ID: {SubscriptionId} Error: {Error}", ContactId.Value, error);
                }
                _messageStore.Add(_editContext.Field(nameof(_contactModel.ContactType)), "There was a problem updating the subscription information. Please try again but if this issue persists then please report a bug.");
                _editContext.NotifyValidationStateChanged();
                return;
            }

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
            logger.LogError(ex, "Error updating subscription information");
            _messageStore.Add(_editContext.Field(nameof(_contactModel.ContactType)), "There was a problem updating the subscription information. Please try again but if this issue persists then please report a bug.");
            _editContext.NotifyValidationStateChanged();
        }
    }

    private async Task SendEmailVerificationAsync(SubscribeRecord subscription)
    {
        try
        {
            // Update the verification code and expiry (userPresent: false means automatic send)
            var updatedResult = await subscribeRecordRepository.UpdateVerificationCode(subscription, userPresent: false, _cts.Token);
            if (!updatedResult.IsSuccess)
            {
                logger.LogWarning("Failed to update verification code for subscription {SubscriptionId}", subscription.Id);
                return;
            }

            SubscribeRecord returnedSubscription = updatedResult.Value;
            if (returnedSubscription.VerificationExpiryUtc is not DateTimeOffset expiry)
            {
                logger.LogWarning("Verification expiry is null for subscription {SubscriptionId}", subscription.Id);
                return;
            }

            logger.LogInformation("Sending email verification notification");

            // TODO: Implement proper verification link generation
            // The verification link should include the verification code and subscription ID
            // Example: /verify/{subscriptionId}?code={verificationCode}
            await govNotifyEmailSender.SendEmailVerificationLinkNotification(
                returnedSubscription.EmailAddress,
                returnedSubscription.ContactName,
                requesterName: "Unknown",
                verificationLink: "To fix",
                expiry
            );
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending email verification notification for subscription {SubscriptionId}", subscription.Id);
        }
    }

}
