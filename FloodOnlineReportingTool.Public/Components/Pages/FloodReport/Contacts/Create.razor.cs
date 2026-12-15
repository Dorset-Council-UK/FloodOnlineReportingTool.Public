using FloodOnlineReportingTool.Contracts.Shared;
using FloodOnlineReportingTool.Database.Models.Contact;
using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;
using FloodOnlineReportingTool.Database.Models.Results;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Database.Services;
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

public partial class Create(
    ILogger<Create> logger,
    NavigationManager navigationManager,
    IContactRecordRepository contactRepository,
    ISubscribeRecordRepository subscribeRecordRepository,
    SessionStateService scopedSessionStorage,
    IGovNotifyEmailSender govNotifyEmailSender,
    SubscriptionInvitationService invitationService
) : IPageOrder, IAsyncDisposable
{
    // Public Properties
    public string Title { get; set; } = ContactPages.Create.Title;
    public IReadOnlyCollection<GdsBreadcrumb> Breadcrumbs { get; set; } = [
        GeneralPages.Home.ToGdsBreadcrumb(),
        FloodReportPages.Overview.ToGdsBreadcrumb(),
        ContactPages.Summary.ToGdsBreadcrumb(),
    ];

    // Parameters
    [CascadingParameter]
    public Task<AuthenticationState>? AuthenticationState { get; set; }

    [CascadingParameter]
    public EditContext EditContext { get; set; } = default!;

    // Private Fields
    private EditContext _editContext = default!;
    private ValidationMessageStore _messageStore = default!;
    private ContactModel? _contactModel;
    private Guid _floodReportSourceId;
    private string? _userId;
    private bool _isLoading = true;
    private bool _contactSaved;
    private readonly CancellationTokenSource _cts = new();

    // Public Properties
    public IReadOnlyCollection<ContactRecordType> ContactTypes = [];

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
        if (_contactModel == null)
        {
            _contactModel = new();
            _editContext = new(_contactModel);
            _editContext.SetFieldCssClassProvider(new GdsFieldCssClassProvider());
            _messageStore = new(_editContext);
            ContactTypes = CreateContactTypeOptions();
        }

        // Check if user is authenticated
        if (AuthenticationState is not null)
        {

            var authState = await AuthenticationState;
            var user = authState.User;
            _userId = user.UserId;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            var user = AuthenticationState is null ? null : (await AuthenticationState).User;
            if (user?.Identity?.IsAuthenticated != true)
            {
                logger.LogWarning("Additional contacts require an authenticated user.");
                navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
                return;
            }

            _floodReportSourceId = await scopedSessionStorage.GetFloodReportSourceId();
            var reportOwnerSubscribeRecord = await subscribeRecordRepository.GetReportOwnerContactByReport(_floodReportSourceId, _cts.Token);
            if (reportOwnerSubscribeRecord is null)
            {
                // This is not allowed, setup an owner
                navigationManager.NavigateTo(SubscriptionPages.Home.Url);
                return;
            }

            var contacts = await contactRepository.GetContactsByReport(_floodReportSourceId, _cts.Token);
            if (!contacts.Any(contact => !string.IsNullOrWhiteSpace(_userId) &&
                string.Equals(contact.ContactUserId, _userId, StringComparison.Ordinal) &&
                contact.SubscribeRecords.Any(subscription => subscription.IsRecordOwner)))
            {
                logger.LogWarning("User is not the owner of the requested report.");
                navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
                return;
            }

            // This is a create page, so we need to get the unused contact types only
            var allTypes = await contactRepository.GetUnusedRecordTypes(_floodReportSourceId, _cts.Token);
            ContactTypes = [.. allTypes];

            _isLoading = false;
            StateHasChanged();
            
        }
    }

    // Private Methods

    private async Task OnSubmit()
    {
        if (_contactSaved)
        {
            navigationManager.NavigateTo(ContactPages.Summary.Url);
            return;
        }

        _messageStore.Clear();

        var user = AuthenticationState is null ? null : (await AuthenticationState).User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            logger.LogWarning("An unauthorised user attempted to add an additional contact.");
            navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
            return;
        }

        var contacts = await contactRepository.GetContactsByReport(_floodReportSourceId, _cts.Token);
        if (contacts.SelectMany(contact => contact.SubscribeRecords).Count(subscription => !subscription.IsRecordOwner) >= 2)
        {
            _messageStore.Add(_editContext.Field(nameof(_contactModel.ContactType)), "You can add up to two additional contacts.");
            _editContext.NotifyValidationStateChanged();
            return;
        }

        // Manual FluentValidation - only runs on submit
        var validator = new ContactModelValidator();
        var validationResult = await validator.ValidateAsync(_contactModel, _cts.Token);

        if (!validationResult.IsValid)
        {
            // Add FluentValidation errors to EditContext
            foreach (var error in validationResult.Errors)
            {
                var fieldIdentifier = _editContext.Field(error.PropertyName);
                _messageStore.Add(fieldIdentifier, error.ErrorMessage);
            }

            _editContext.NotifyValidationStateChanged();
            StateHasChanged();
            return;
        }

        await CreateContact();
    }

    private async Task CreateContact()
    {
        logger.LogDebug("Creating contact information");
        var errorFieldIdentifier = _editContext.Field(nameof(_contactModel.ContactType));
        try
        {
            if (_contactModel == null)
            {
                logger.LogError("There was a problem creating contact information");
                return;
            }

            // Generate a contact record
            SubscribeRecordDto subscribeRecordDto = new()
            {
                ContactType = _contactModel.ContactType!.Value,
                ContactName = _contactModel.ContactName!,
                EmailAddress = _contactModel.EmailAddress!,
                PhoneNumber = _contactModel.PhoneNumber,
                IsRecordOwner = false,
            };

            var contactRecords = await contactRepository.GetContactsByReport(_floodReportSourceId, _cts.Token);
            var ownerContact = contactRecords.FirstOrDefault(contact =>
                !string.IsNullOrWhiteSpace(_userId) &&
                string.Equals(contact.ContactUserId, _userId, StringComparison.Ordinal) &&
                contact.SubscribeRecords.Any(subscription => subscription.IsRecordOwner));
            if (ownerContact is null)
            {
                logger.LogWarning("Cannot add a contact to a report not owned by the current user.");
                navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
                return;
            }
            var contactRecordId = ownerContact.Id;

            // Get authentication state
            var currentUserEmail = string.Empty;
            if (AuthenticationState is not null)
            {
                var authState = await AuthenticationState;
                currentUserEmail = authState.User.Email;
            }
            var generatedSubscribeRecord = await subscribeRecordRepository.Create(contactRecordId, subscribeRecordDto, currentUserEmail, userPresent: false, _cts.Token);
            if (!generatedSubscribeRecord.IsSuccess)
            {
                foreach(var error in generatedSubscribeRecord.Errors)
                {
                    logger.LogError("Error creating subscribe record: {ErrorMessage}", error);
                }
                _messageStore.Add(errorFieldIdentifier, $"There was a problem creating the contact information. Please try again but if this issue happens again then please report a bug.");
                _editContext.NotifyValidationStateChanged();
                return;
            }

            _contactSaved = true;
            SubscribeRecord subscription = generatedSubscribeRecord.Value;
            if (!subscription.IsEmailVerified)
            {
                var expiry = subscription.VerificationExpiryUtc ?? throw new InvalidOperationException("The contact invitation has no expiry.");
                var requester = (await AuthenticationState!).User.DisplayName;
                await govNotifyEmailSender.SendEmailVerificationLinkNotification(
                    subscription.EmailAddress,
                    subscription.ContactName,
                    requester,
                    invitationService.CreateLink(subscription),
                    expiry);
            }
        
            logger.LogInformation("Contact information created successfully for report {FloodReportSourceId}", _floodReportSourceId);
            navigationManager.NavigateTo(ContactPages.Summary.Url);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "There was a problem saving the contact or sending its invitation. Contact saved: {ContactSaved}", _contactSaved);
            _messageStore.Add(errorFieldIdentifier, _contactSaved
                ? "The contact was saved, but the invitation could not be sent. Return to your contacts, cancel the invitation and add the contact again. Viewing the saved contact requires identity verification."
                : "There was a problem creating the contact information. Please try again. If the problem continues, please report a bug.");
            _editContext.NotifyValidationStateChanged();
        }
    }

    private IReadOnlyCollection<ContactRecordType> CreateContactTypeOptions()
    {

        var allTypes = Enum.GetValues<ContactRecordType>();

        return [.. allTypes];
    }
}
