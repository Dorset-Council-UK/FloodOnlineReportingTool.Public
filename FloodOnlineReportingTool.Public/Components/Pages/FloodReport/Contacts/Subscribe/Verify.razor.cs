using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.GovNotify.Models;
using FloodOnlineReportingTool.GovNotify.Services;
using FloodOnlineReportingTool.Public.Models.FloodReport.Contact.Subscribe;
using FloodOnlineReportingTool.Public.Models.Order;
using FloodOnlineReportingTool.Public.Services;
using GdsBlazorComponents;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using System.Globalization;
using System.Security.Cryptography;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Contacts.Subscribe;

public partial class Verify(
    ILogger<Verify> logger,
    ISubscribeRecordRepository subscribeRecordRepository,
    SessionStateService scopedSessionStorage,
    NavigationManager navigationManager,
    SubscriptionInvitationService invitationService,
    IGovNotifyClient govNotifyClient,
    IHostEnvironment environment
) : IPageOrder, IAsyncDisposable
{
    // Private Fields
    private readonly CancellationTokenSource _cts = new();
    private Guid _verificationId = Guid.Empty;
    private SubscribeRecord? _subscribeRecord;
    private bool _isLoading = true;
    private bool? isResent;
    private EditContext _editContext = default!;
    private ValidationMessageStore _messageStore = default!;
    private VerifyModel Model { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "invitation")]
    public string? Invitation { get; set; }

    private bool _invitationComplete;
    private bool _invitationAccepted;
    private string? _invitationError;

    private async Task RespondToInvitationAsync(bool accept)
    {
        try
        {
            var (id, code) = invitationService.Read(Invitation!);
            if (!await subscribeRecordRepository.RespondToInvitation(id, code, accept, _cts.Token))
            {
                logger.LogWarning("An invalid, expired or already used contact invitation was submitted.");
                _invitationError = "This invitation is no longer valid. Ask the report owner to cancel it and add the contact again.";
                return;
            }

            _invitationComplete = true;
            _invitationAccepted = accept;
        }
        catch (CryptographicException)
        {
            logger.LogWarning("An invalid or expired contact invitation was submitted.");
            _invitationError = "This invitation is no longer valid. Ask the report owner to cancel it and add the contact again.";
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unable to save the contact invitation response.");
            _invitationError = "We could not confirm your choice. Please reopen the invitation and try again. If the problem continues, contact support.";
        }
    }

    // Public Properties
    public string Title { get; set; } = SubscriptionPages.Verify.Title;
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
            // Suppressing exception during disposal to prevent issues during component teardown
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
        if (firstRender && Invitation is null)
        {
            _verificationId = await scopedSessionStorage.GetVerificationId();

            _subscribeRecord = await subscribeRecordRepository.Get(_verificationId, _cts.Token);
            if (_subscribeRecord == null)
            {
                logger.LogWarning("No subscription record found for verification ID {VerificationId}", _verificationId);
                // Handle missing subscription record as needed
                _isLoading = false;
                StateHasChanged();
                return;
            }

            Model = new VerifyModel
            {
                Id = _subscribeRecord.Id,
                ContactName = _subscribeRecord.ContactName,
                EmailAddress = _subscribeRecord.EmailAddress,
                IsEmailVerified = _subscribeRecord.IsEmailVerified,
                ContactType = _subscribeRecord.ContactType,
            };

            // Recreate the EditContext with the new Model instance
            _editContext = new(Model);
            _editContext.SetFieldCssClassProvider(new GdsFieldCssClassProvider());
            _messageStore = new(_editContext);

            _isLoading = false;
            StateHasChanged();
        }
    }

    private async Task OnSubmit()
    {
        _messageStore.Clear();

        var isValid = await _editContext.ValidateAsync(_cts.Token);
        if (!isValid)
        {
            return;
        }

        if (Model.EnteredCodeNumber is not int enteredCode)
        {
            return;
        }

        bool verified = await subscribeRecordRepository.Verify(Model.Id, enteredCode, _cts.Token);
        if (!verified)
        {
            logger.LogWarning("Incorrect verification code entered.");
            _messageStore.Add(_editContext.Field(nameof(Model.EnteredCodeNumber)), "The code you provided was not correct. Please try again or request a new code.");
            _editContext.NotifyValidationStateChanged();
            return;
        }
        navigationManager.NavigateTo(ContactPages.Summary.Url);
    }

    private async Task OnResend()
    {
        isResent = false;

        var subscribeRecord = await subscribeRecordRepository.Get(_verificationId, _cts.Token);
        if (subscribeRecord == null)
        {
            StateHasChanged();
            return;
        }
        var updatedSubscription = await subscribeRecordRepository.UpdateVerificationCode(subscribeRecord, userPresent: true, _cts.Token);
        if (!updatedSubscription.IsSuccess)
        {
            StateHasChanged();
            return;
        }

        SubscribeRecord returnedSubscription = updatedSubscription.Value;
        if (returnedSubscription.VerificationExpiryUtc is not DateTimeOffset expiry)
        {
            StateHasChanged();
            return;
        }

        try
        {
            logger.LogInformation("Sending email verification notification");
            EmailVerificationNotification notification = new()
            {
                EmailAddress = returnedSubscription.EmailAddress,
                FromDevelopment = environment.IsDevelopment(),
                ContactDisplayName = returnedSubscription.ContactName,
                VerifyCode = returnedSubscription.VerificationCode?.ToString(CultureInfo.CurrentCulture) ?? "",
            };
            var responseId = await govNotifyClient.SendEmailVerificationNotification(notification);
            isResent = responseId != null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending email verification notification: {ErrorMessage}", ex.Message);
        }

        StateHasChanged();
        return;
    }
}