using FloodOnlineReportingTool.Contracts.Shared;
using FloodOnlineReportingTool.Database.Models.Contact;
using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;
using FloodOnlineReportingTool.Database.Models.Results;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Database.Services;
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
    IGovNotifyEmailSender govNotifyEmailSender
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
            _floodReportSourceId = await scopedSessionStorage.GetFloodReportSourceId();
            var reportOwnerSubscribeRecord = await subscribeRecordRepository.GetReportOwnerContactByReport(_floodReportSourceId, _cts.Token);
            if (reportOwnerSubscribeRecord is null)
            {
                // This is not allowed, setup an owner
                navigationManager.NavigateTo($"{SubscriptionPages.Home.Url}?Owns=true");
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
        _messageStore.Clear();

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

            Guid? contactRecordId = null;
            var contactRecords = await contactRepository.GetContactsByReport(_floodReportSourceId, _cts.Token);
            if (contactRecords.Count == 0)
            {
                var result = await contactRepository.Create(_userId, _floodReportSourceId, _cts.Token);
                (Guid? id, string? error) createOutcome = result switch
                {
                    ContactRecord contact => (contact.Id, null),
                    ContactRecordAlreadyExists => (null, "Cannot create contact record for user, a record already exists."),
                    FloodReportSourceNotFound => (null, "Cannot create contact record, no flood report found."),
                    FloodReportSourceInvalidId => (null, "Cannot create contact record with empty flood report ID."),
                };

                if (createOutcome.error is not null)
                {
                    logger.LogWarning("{Failure}", createOutcome.error);
                    _messageStore.Add(errorFieldIdentifier, createOutcome.error);
                    _editContext.NotifyValidationStateChanged();
                    return;
                }

                contactRecordId = createOutcome.id;
            }
            else
            {
                contactRecordId = contactRecords.FirstOrDefault()?.Id;
            }

            if (contactRecordId is null)
            {
                logger.LogError("Couldn't create a contact record.");
                _messageStore.Add(errorFieldIdentifier, "Sorry, something went wrong");
                _editContext.NotifyValidationStateChanged();
                return;
            }

            // Get authentication state
            var currentUserEmail = string.Empty;
            if (AuthenticationState is not null)
            {
                var authState = await AuthenticationState;
                currentUserEmail = authState.User.Email;
            }
            var generatedSubscribeRecord = await subscribeRecordRepository.Create(contactRecordId.Value, subscribeRecordDto, currentUserEmail, userPresent: false, _cts.Token);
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

            // TODO: Why create a new subscribe record and then update the verification code immediately?

            SubscribeRecord subscribeRecord = generatedSubscribeRecord.Value;
            if (!subscribeRecord.IsEmailVerified && !subscribeRecord.IsRecordOwner)
            {
                var updateResult = await subscribeRecordRepository.UpdateVerificationCode(subscribeRecord, userPresent: false, _cts.Token);
                if (!updateResult.IsSuccess)
                {
                    foreach (var error in updateResult.Errors)
                    {
                        logger.LogError("Error updating verification code: {ErrorMessage}", error);
                    }
                    navigationManager.NavigateTo(ContactPages.Summary.Url);
                    return;
                }

                SubscribeRecord returnedSubscription = updateResult.Value;
                if (returnedSubscription.VerificationExpiryUtc is not DateTimeOffset expiry)
                {
                    logger.LogError("Error sending email verification notification");
                    navigationManager.NavigateTo(ContactPages.Summary.Url);
                    return;
                }

                try
                {
                    logger.LogInformation("Sending email verification notification");
                    // TODO: fix this, how do we create and send link emails?
                    var sentNotification = await govNotifyEmailSender.SendEmailVerificationLinkNotification(
                        returnedSubscription.EmailAddress,
                        returnedSubscription.ContactName,
                        "Unknown",
                        "To fix",
                        expiry
                        );
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error sending email verification notification: {ErrorMessage}", ex.Message);
                }
            }
        
            logger.LogInformation("Contact information created successfully for report {FloodReportSourceId}", _floodReportSourceId);
            navigationManager.NavigateTo(ContactPages.Summary.Url);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "There was a problem creating contact information");
            _messageStore.Add(errorFieldIdentifier, $"There was a problem creating the contact information. Please try again but if this issue happens again then please report a bug.");
            _editContext.NotifyValidationStateChanged();
        }
    }

    private IReadOnlyCollection<ContactRecordType> CreateContactTypeOptions()
    {

        var allTypes = Enum.GetValues<ContactRecordType>();

        return [.. allTypes];
    }
}
