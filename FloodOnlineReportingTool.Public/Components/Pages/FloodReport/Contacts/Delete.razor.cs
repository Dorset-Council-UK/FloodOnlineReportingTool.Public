using FloodOnlineReportingTool.Contracts.Shared;
using FloodOnlineReportingTool.Database.Models;
using FloodOnlineReportingTool.Database.Models.Results;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Models.FloodReport.Contact;
using FloodOnlineReportingTool.Public.Models.Order;
using FloodOnlineReportingTool.Public.Services;
using GdsBlazorComponents;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using System.Security.Claims;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Contacts;

public partial class Delete(
    ILogger<Delete> logger,
    NavigationManager navigationManager,
    SessionStateService scopedSessionStorage,
    IContactRecordRepository contactRepository,
    ISubscribeRecordRepository subscribeRecordRepository
) : IPageOrder, IAsyncDisposable
{
    // Public Properties
    public string Title { get; set; } = ContactPages.Delete.Title;
    public IReadOnlyCollection<GdsBreadcrumb> Breadcrumbs { get; set; } = [
        GeneralPages.Home.ToGdsBreadcrumb(),
        FloodReportPages.Overview.ToGdsBreadcrumb(),
        ContactPages.Summary.ToGdsBreadcrumb(),
    ];

    // Parameters
    [Parameter]
    public Guid? ContactId { get; set; }

    [CascadingParameter]
    public Task<AuthenticationState>? AuthenticationState { get; set; }

    // Private Fields
    private ContactModel? _contactModel;
    private EditContext _editContext = default!;
    private ValidationMessageStore _messageStore = default!;
    private Guid _contactId = Guid.Empty;
    private bool _isLoading = true;
    private bool _deletePermited = true;
    private readonly CancellationTokenSource _cts = new();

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

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            var user = AuthenticationState is null ? null : (await AuthenticationState).User;
            if (user?.Identity?.IsAuthenticated != true)
            {
                logger.LogWarning("User is not permitted to delete a contact record.");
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
            _contactId = ContactId ?? Guid.Empty;

            if (!await CanDeleteContactAsync())
            {
                logger.LogWarning("User is not permitted to delete this contact record.");
                navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
                return;
            }

            var floodReportSourceId = await scopedSessionStorage.GetFloodReportSourceId();
            var reportOwnerSubscribeRecord = await subscribeRecordRepository.GetReportOwnerContactByReport(floodReportSourceId, _cts.Token);
            if (reportOwnerSubscribeRecord is null)
            {
                // This is not allowed, setup an owner
                navigationManager.NavigateTo($"{SubscriptionPages.Home.Url}?Owns=true");
                return;
            }

            // Setup model and edit context
            if (_contactModel == null)
            {
                _contactModel = await GetContact();

                if (_contactModel != null)
                {
                    _editContext = new(_contactModel);
                    _messageStore = new(_editContext);
                }
            }

            _isLoading = false;
            StateHasChanged();

        }
    }

    private async Task OnValidSubmit()
    {
        logger.LogDebug("Deleting contact information");

        if (AuthenticationState is null || !SubscriptionAccess.CanManageAdditionalContacts((await AuthenticationState).User))
        {
            logger.LogWarning("User attempted to delete a contact record without permission.");
            navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
            return;
        }

        if (!await CanDeleteContactAsync())
        {
            logger.LogWarning("User attempted to delete a contact record without report ownership.");
            navigationManager.NavigateTo(GeneralPages.AccessDenied.Url);
            return;
        }

        if (_contactModel?.Id == null || _contactModel?.ContactType == null || !_deletePermited)
        {
            logger.LogWarning("Contact record is not available for deletion.");
            return;
        }

        try
        {
            Guid contactRecordId = _contactModel.Id.Value;
            ContactRecordType contactRecordType = _contactModel.ContactType.Value;

            // Send deletion confirmation email just before deleting
            // TODO - enable this once notification is available
            //var sentNotification = await govNotifyEmailSender.SendContactDeletedNotification(_contactModel.EmailAddress!, _contactModel!.ContactName!, _floodReportReference, contactRecordType);

            var result = await contactRepository.DeleteById(contactRecordId, contactRecordType, _cts.Token);
            string? errorMessage = result switch
            {
                ContactRecordDeleted => null,
                ContactRecordNotFound => "Contact record not found",
                SubscribeRecordNotFound => "Subscription not found",
            };
            if (errorMessage is not null)
            {
                _messageStore.Add(_editContext.Field(nameof(_contactModel.ContactType)), errorMessage);
                _editContext.NotifyValidationStateChanged();
                return;
            }

            // Navigate back to contacts home
            logger.LogInformation("Contact information deleted successfully for user");
            navigationManager.NavigateTo(ContactPages.Summary.Url);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "There was a problem deleting contact information");
            _messageStore.Add(
                _editContext.Field(nameof(_contactModel.ContactType)),
                $"There was a problem deleting the contact information. Please try again. If the problem continues, please contact support.");
            _editContext.NotifyValidationStateChanged();
        }
    }

    // Private Methods

    private async Task<bool> CanDeleteContactAsync()
    {
        var user = AuthenticationState is null ? null : (await AuthenticationState).User;
        if (!SubscriptionAccess.CanManageAdditionalContacts(user) || string.IsNullOrWhiteSpace(user.UserId))
        {
            return false;
        }

        var reportId = await scopedSessionStorage.GetFloodReportSourceId();
        var contacts = await contactRepository.GetContactsByReport(reportId, _cts.Token);
        var contact = contacts.FirstOrDefault(record => record.Id == _contactId &&
            string.Equals(record.ContactUserId, user.UserId, StringComparison.Ordinal) &&
            record.SubscribeRecords.Any(subscription => subscription.IsRecordOwner));
        if (contact is null)
        {
            return false;
        }

        var storedContact = await contactRepository.Get(_contactId, _cts.Token);
        return storedContact?.FloodReportSources.Count == 1 && storedContact.FloodReportSources.Any(report => report.Id == reportId);
    }

    private async Task<ContactModel?> GetContact()
    {
        // Set safe defaults
        _deletePermited = false;

        var contactRecord = await contactRepository.Get(_contactId, _cts.Token);
        if (contactRecord == null)
        {
            return null;
        }

        var floodReportSourceId = await scopedSessionStorage.GetFloodReportSourceId();
        var floodReportSource = contactRecord.FloodReportSources.FirstOrDefault(frs => frs.Id == floodReportSourceId);
        if (contactRecord.FloodReportSources.Count == 1 && floodReportSource != null)
        {
            _deletePermited = true;
        }

        return contactRecord.ToContactModel();
    }
}
