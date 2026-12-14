using FloodOnlineReportingTool.Database.Models.Contact;
using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Database.Services;
using FloodOnlineReportingTool.Public.Models.FloodReport.Contact.Subscribe;
using FloodOnlineReportingTool.Public.Models.Order;
using FloodOnlineReportingTool.Public.Services;
using FloodOnlineReportingTool.Public.Validators.Contacts;
using GdsBlazorComponents;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using System.Security.Claims;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Contacts.Subscribe;

public partial class Index(
    ILogger<Index> logger,
    IContactRecordRepository contactRepository,
    ISubscribeRecordRepository subscribeRecordRepository,
    NavigationManager navigationManager,
    SessionStateService scopedSessionStorage
) : IPageOrder, IAsyncDisposable
{
    // Parameters
    [CascadingParameter]
    public Task<AuthenticationState>? AuthenticationState { get; set; }

    public required SubscribeModel Model { get; set; } = default!;

    // Private Fields
    private readonly CancellationTokenSource _cts = new();
    private string? _userID;
    private string _userEmail = string.Empty;
    private bool _isLoading = true;
    private EditContext _editContext = default!;
    private ValidationMessageStore _messageStore = default!;

    // Public Properties
    public string Title { get; set; } = SubscriptionPages.Home.Title;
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

    protected override async Task OnParametersSetAsync()
    {
        _isLoading = true;

        // Check if user is authenticated
        var user = AuthenticationState is null ? null : (await AuthenticationState).User;
        _userID = user?.IsAuthenticated == true ? user.UserId : null;
        _userEmail = user?.IsAuthenticated == true ? user.Email : string.Empty;
        if (string.IsNullOrWhiteSpace(_userID) || string.IsNullOrWhiteSpace(_userEmail))
        {
            logger.LogWarning("Subscription setup requires an authenticated user with an email address.");
            navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
            return;
        }

        var report = await GetAuthorizedReportAsync();
        if (report is null)
        {
            return;
        }

        if (await TryUseExistingOwnerSubscriptionAsync(report.Value.Id, report.Value.Contacts, _userID))
        {
            return;
        }

        PrefillContactDetails(user!.DisplayName);
        _isLoading = false;
    }

    private async Task<bool> TryUseExistingOwnerSubscriptionAsync(
        Guid reportId, IReadOnlyCollection<ContactRecord> reportContacts, string userId)
    {
        // Check if this user already has a contact record
        var contactRecord = reportContacts.FirstOrDefault();
        SubscribeRecord? recordOwner;
        if (contactRecord is not null)
        {
            recordOwner = contactRecord.SubscribeRecords.FirstOrDefault(subscription => subscription.IsRecordOwner);
        }
        else
        {
            contactRecord = await contactRepository.Get(userId, _cts.Token);
            recordOwner = contactRecord is null ? null : (await subscribeRecordRepository.GetAll(contactRecord.Id, _cts.Token))
                .FirstOrDefault(subscription => subscription.IsRecordOwner);
        }

        if (contactRecord is null || recordOwner is null)
        {
            return false;
        }

        // Connect to the existing record and skip the subscription setup steps
        if (!reportContacts.Any(contact => contact.Id == contactRecord.Id))
        {
            var result = await contactRepository.LinkContactByReport(reportId, contactRecord.Id, _cts.Token);
            if (result is not ContactRecord)
            {
                logger.LogWarning("Could not link contact record to flood report: {Result}", result);
                ShowSaveError();
                _isLoading = false;
                return true;
            }
        }

        await scopedSessionStorage.SaveVerificationId(recordOwner.Id);
        navigationManager.NavigateTo(ContactPages.Summary.Url);
        return true;
    }

    private void PrefillContactDetails(string displayName)
    {
        // Pre-fill email if known
        if (string.IsNullOrWhiteSpace(Model.ContactName))
        {
            Model.ContactName = displayName;
        }

        if (string.IsNullOrWhiteSpace(Model.EmailAddress))
        {
            Model.EmailAddress = _userEmail;
        }

        // Notify EditContext of changes
        if (!string.IsNullOrWhiteSpace(Model.ContactName))
        {
            _editContext.NotifyFieldChanged(_editContext.Field(nameof(Model.ContactName)));
        }
        if (!string.IsNullOrWhiteSpace(Model.EmailAddress))
        {
            _editContext.NotifyFieldChanged(_editContext.Field(nameof(Model.EmailAddress)));
        }
    }

    private async Task OnSubmit()
    {
        if (_isLoading)
        {
            return;
        }

        _messageStore.Clear();

        if (string.IsNullOrWhiteSpace(_userID) || string.IsNullOrWhiteSpace(_userEmail) ||
            !string.Equals(Model.EmailAddress, _userEmail, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Owner subscription must use the authenticated user's email address.");
            _messageStore.Add(_editContext.Field(nameof(Model.EmailAddress)), "Use the email address from your sign-in account.");
            _editContext.NotifyValidationStateChanged();
            return;
        }

        if (!await ValidateSubmissionAsync())
        {
            return;
        }

        var report = await GetAuthorizedReportAsync();
        if (report is null)
        {
            return;
        }

        var recordOwner = await GetOrCreateOwnerSubscriptionAsync(report.Value.Id, report.Value.Contacts, _userID);
        if (recordOwner is null)
        {
            return;
        }

        await scopedSessionStorage.SaveVerificationId(recordOwner.Id);
        navigationManager.NavigateTo(ContactPages.Summary.Url);
    }

    private async Task<bool> ValidateSubmissionAsync()
    {
        // Manual FluentValidation - only runs on submit
        var validator = new IndexValidator();
        var validationResult = await validator.ValidateAsync(Model, _cts.Token);
        if (validationResult.IsValid)
        {
            return true;
        }

        // Add FluentValidation errors to EditContext
        foreach (var error in validationResult.Errors)
        {
            _messageStore.Add(_editContext.Field(error.PropertyName), error.ErrorMessage);
        }

        _editContext.NotifyValidationStateChanged();
        return false;
    }

    private async Task<SubscribeRecord?> GetOrCreateOwnerSubscriptionAsync(
        Guid reportId, IReadOnlyCollection<ContactRecord> reportContacts, string userId)
    {
        // Generate a contact record
        var contactRecord = reportContacts.FirstOrDefault();
        SubscribeRecord? recordOwner = contactRecord?.SubscribeRecords.FirstOrDefault(subscription => subscription.IsRecordOwner);
        if (contactRecord is null)
        {
            contactRecord = await contactRepository.Get(userId, _cts.Token);
            if (contactRecord is null)
            {
                var result = await contactRepository.Create(userId, reportId, _cts.Token);
                if (result is not ContactRecord created)
                {
                    logger.LogWarning("Could not create an owner contact: {Result}", result);
                    ShowSaveError();
                    return null;
                }
                contactRecord = created;
            }
            else
            {
                var result = await contactRepository.LinkContactByReport(reportId, contactRecord.Id, _cts.Token);
                if (result is not ContactRecord)
                {
                    logger.LogWarning("Could not link contact record to flood report: {Result}", result);
                    ShowSaveError();
                    return null;
                }

                recordOwner = (await subscribeRecordRepository.GetAll(contactRecord.Id, _cts.Token))
                    .FirstOrDefault(subscription => subscription.IsRecordOwner);
            }
        }

        return recordOwner ?? await CreateOwnerSubscriptionAsync(contactRecord.Id);
    }

    private async Task<SubscribeRecord?> CreateOwnerSubscriptionAsync(Guid contactRecordId)
    {
        SubscribeRecordDto subscribeRecordDto = new()
        {
            ContactType = Model.ContactType,
            ContactName = Model.ContactName,
            EmailAddress = _userEmail,
            IsRecordOwner = true,
        };

        var result = await subscribeRecordRepository.Create(contactRecordId, subscribeRecordDto, _userEmail, userPresent: true, _cts.Token);
        if (!result.IsSuccess)
        {
            foreach (var error in result.Errors)
            {
                logger.LogWarning("Could not create the owner subscription: {ErrorMessage}", error);
            }
            ShowSaveError();
            return null;
        }

        if (!result.Value.IsEmailVerified)
        {
            logger.LogError("The authenticated owner's email was not marked as verified.");
            ShowSaveError();
            return null;
        }

        return result.Value;
    }

    private async Task<(Guid Id, IReadOnlyCollection<ContactRecord> Contacts)?> GetAuthorizedReportAsync()
    {
        var reportId = await scopedSessionStorage.GetFloodReportSourceId();
        if (reportId == Guid.Empty)
        {
            logger.LogWarning("Subscription setup requires a flood report in the current session.");
            navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
            return null;
        }

        var contacts = await contactRepository.GetContactsByReport(reportId, _cts.Token);
        if (contacts.Any(contact => !string.Equals(contact.ContactUserId, _userID, StringComparison.Ordinal)))
        {
            logger.LogWarning("User attempted to set up a subscription for a report owned by another user.");
            navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
            return null;
        }

        return (reportId, contacts);
    }

    // Error handling back into the Razor. Use validation message store or ErrorBoundary
    private void ShowSaveError()
    {
        _messageStore.Add(_editContext.Field(nameof(Model.ErrorMessage)), "Sorry, something went wrong");
        _editContext.NotifyValidationStateChanged();
    }

}