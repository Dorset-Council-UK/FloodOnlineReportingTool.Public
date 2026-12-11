using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Models.Order;
using FloodOnlineReportingTool.Public.Services;
using GdsBlazorComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.WebUtilities;
using System.Security.Claims;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Create;

public partial class Confirmation(
    ILogger<Confirmation> logger,
    IEligibilityCheckRepository eligibilityRepository,
    IFloodReportSourceRepository floodReportSourceRepository,
    SessionStateService scopedSessionStorage,
    IAuthorizationService authorizationService,
    NavigationManager navigationManager
) : IPageOrder, IAsyncDisposable
{
    [SupplyParameterFromQuery]
    private string? Reference { get; set; }

    [CascadingParameter]
    public Task<AuthenticationState>? AuthenticationState { get; set; }

    // Private Fields
    private readonly CancellationTokenSource _cts = new();
    private bool _isLoading = true;
    private bool _isAuthenticated = false;
    private bool _isReader = false;
    private bool _isSessionOwner = false;
    private bool _isContactOwner = false;
    private Guid _floodReportSourceId = Guid.Empty;

    // Public Properties
    public string Title { get; set; } = FloodReportCreatePages.Confirmation.Title;
    public IReadOnlyCollection<GdsBreadcrumb> Breadcrumbs { get; set; } = [
        GeneralPages.Home.ToGdsBreadcrumb(),
        FloodReportPages.Home.ToGdsBreadcrumb(),
    ];

    internal static string SubscriptionUrl => SubscriptionPages.Home.Url;
    internal static string RegisterLoginUrl => $"{AccountPages.SignIn.Url}?redirectUri={Uri.EscapeDataString(SubscriptionUrl)}";
    private static string EmailRegistrationUrl => QueryHelpers.AddQueryString(RegisterLoginUrl, "prompt", "create");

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
            if (string.IsNullOrWhiteSpace(Reference))
            {
                logger.LogError("Reference is missing in the query string for the confirmation page");
            }

            if (AuthenticationState is not null)
            {
                var authState = await AuthenticationState;
                _isAuthenticated = authState.User.Identity?.IsAuthenticated == true;
                if (_isAuthenticated)
                {
                    var readerPolicyCheck = await authorizationService.AuthorizeAsync(authState.User, PolicyNames.Reader);
                    _isReader = readerPolicyCheck.Succeeded;
                    logger.LogInformation("User is signed in, reader policy: {IsReader}", _isReader);

                    string? userId = authState.User.UserId;
                    if (!string.IsNullOrWhiteSpace(userId) && !string.IsNullOrWhiteSpace(Reference))
                    {
                        var report = await floodReportSourceRepository.ReportedByUser(userId, Reference.ReplaceLineEndings(""), _cts.Token);
                        _isContactOwner = report is not null;
                        _floodReportSourceId = report?.Id ?? Guid.Empty;
                        logger.LogInformation("Signed in user, contact owner: {IsContactOwner}, flood report source ID: {FloodReportSourceId}", _isContactOwner, _floodReportSourceId);
                    }
                }
            }

            if (!_isContactOwner && !string.IsNullOrWhiteSpace(Reference))
            {
                var eligibilityCheck = await eligibilityRepository.GetByReference(Reference, _cts.Token);
                _floodReportSourceId = eligibilityCheck?.FloodReportSource?.Id ?? Guid.Empty;

                var sessionFloodReportSourceId = await scopedSessionStorage.GetFloodReportSourceId();
                _isSessionOwner = sessionFloodReportSourceId != Guid.Empty && sessionFloodReportSourceId == _floodReportSourceId;
                logger.LogInformation("Session owner: {IsSessionOwner}, flood report source ID: {FloodReportSourceId}", _isSessionOwner, _floodReportSourceId);

                if (_isSessionOwner && !_isAuthenticated)
                {
                    var sessionConfirmationAccessConsumed = await scopedSessionStorage.GetConfirmationAccessConsumed();
                    var sessionConfirmationLoginPending = await scopedSessionStorage.GetConfirmationLoginPending();
                    if (!sessionConfirmationAccessConsumed || sessionConfirmationLoginPending)
                    {
                        await scopedSessionStorage.SaveConfirmationAccessConsumed(consumed: true);
                    }
                }
            }

            if (_isAuthenticated && (_isContactOwner || _isSessionOwner))
            {
                await scopedSessionStorage.SaveFloodReportSourceId(_floodReportSourceId);
                await scopedSessionStorage.SaveConfirmationAccessConsumed(consumed: true);
                await scopedSessionStorage.SaveConfirmationLoginPending(pending: false);
                navigationManager.NavigateTo(SubscriptionUrl);
                return;
            }

            _isLoading = false;
            StateHasChanged();

            bool hasAccess = (_isAuthenticated && _isReader) || _isContactOwner || _isSessionOwner;
            if (!hasAccess)
            {
                logger.LogWarning("Access denied to confirmation page. Session owner and contact owner could not be worked out.");
                navigationManager.NavigateTo(GeneralPages.AccessDenied.Url, forceLoad: true);
                return;
            }
        }
    }

    private async Task OnRegisterLoginClickedAsync(string destination)
    {
        await scopedSessionStorage.SaveConfirmationLoginPending(pending: true);
        await InvokeAsync(StateHasChanged);
        navigationManager.NavigateTo(destination, forceLoad: true);
    }
}
