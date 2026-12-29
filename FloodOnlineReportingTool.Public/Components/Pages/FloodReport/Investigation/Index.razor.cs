using FloodOnlineReportingTool.Database.Models.Investigate;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Public.Models;
using FloodOnlineReportingTool.Public.Models.Order;
using GdsBlazorComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Investigation;

[Authorize]
public partial class Index(
    ILogger<Index> logger,
    ProtectedSessionStorage protectedSessionStorage,
    IFloodReportSourceRepository floodReportSourceRepository
) : IPageOrder, IAsyncDisposable
{
    // Page order properties
    public string Title { get; set; } = InvestigationPages.Home.Title;
    public IReadOnlyCollection<GdsBreadcrumb> Breadcrumbs { get; set; } = [
        GeneralPages.Home.ToGdsBreadcrumb(),
        FloodReportPages.Overview.ToGdsBreadcrumb(),
    ];

    [Parameter]
    public Guid? FloodReportSourceId { get; set; }

    [Parameter]
    public string? FloodReportSourceReference { get; set; }

    private readonly CancellationTokenSource _cts = new();
    // use a resolved flood report source ID because this is what needs to be set into the protected storage
    private Guid? _resolvedFloodReportSourceId;
    private bool _isLoading = true;
    private bool _needsSessionSetup;
    private bool _isSessionSyncPending = true;
    private bool _hasFloodReportSource;
    private bool _hasInvestigation;
    private bool _hasInvestigationStarted;
    private DateTimeOffset? _investigationCreatedUtc;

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

    protected override async Task OnParametersSetAsync()
    {
        _isLoading = true;
        _needsSessionSetup = false;

        try
        {
            if (FloodReportSourceId is not null && FloodReportSourceId != Guid.Empty)
            {
                // We have the FloodReportSourceId parameter
                _resolvedFloodReportSourceId = FloodReportSourceId.Value;
                logger.LogInformation("FloodReportSourceId parameter provided: {FloodReportSourceId}", _resolvedFloodReportSourceId);
            }
            else if (!string.IsNullOrWhiteSpace(FloodReportSourceReference))
            {
                // We have the FloodReportSourceReference parameter, now find the flood report source ID for it
                _resolvedFloodReportSourceId = await floodReportSourceRepository.FindIdByReference(FloodReportSourceReference, _cts.Token);
                logger.LogInformation("FloodReportSourceReference parameter provided: {FloodReportSourceReference}, resolved FloodReportSourceId: {FloodReportSourceId}", FloodReportSourceReference, _resolvedFloodReportSourceId);
            }
            else
            {
                // We don't have either parameter, so we can't resolve the flood report source ID
                _resolvedFloodReportSourceId = null;
                logger.LogWarning("No FloodReportSourceId or FloodReportSourceReference parameter provided, unable to resolve FloodReportSourceId.");
            }

            if (_resolvedFloodReportSourceId is not null && _resolvedFloodReportSourceId != Guid.Empty)
            {
                // Get the basic investigation information for the resolved flood report source ID
                (_hasFloodReportSource, _hasInvestigation, _hasInvestigationStarted, _investigationCreatedUtc) =
                    await floodReportSourceRepository.InvestigationBasicInformation(_resolvedFloodReportSourceId.Value, _cts.Token);
            }
            else
            {
                // reset the state
                _hasFloodReportSource = false;
                _hasInvestigation = false;
                _hasInvestigationStarted = false;
                _investigationCreatedUtc = null;
            }

            // Determine if we need to set up the session storage for the investigation
            _needsSessionSetup = _hasFloodReportSource && !_hasInvestigation && _hasInvestigationStarted;
            if (_needsSessionSetup)
            {
                logger.LogInformation("Investigation session setup needed for FloodReportSourceId: {FloodReportSourceId}", _resolvedFloodReportSourceId);
            }
            else
            {
                logger.LogInformation("No investigation session setup needed for FloodReportSourceId: {FloodReportSourceId}", _resolvedFloodReportSourceId);
            }
        }
        finally
        {
            _isLoading = false;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_isSessionSyncPending)
        {
            return;
        }
        _isSessionSyncPending = false;

        if (_needsSessionSetup && _resolvedFloodReportSourceId is not null && _resolvedFloodReportSourceId != Guid.Empty)
        {
            _needsSessionSetup = false;
            InvestigationDto investigation = new InvestigationDto() with
            {
                FloodReportSourceId = _resolvedFloodReportSourceId.Value,
            };
            await protectedSessionStorage.SetAsync(SessionConstants.Investigation, investigation);
        }
        else
        {
            // Report missing, completed or not active: don't leave another report's data behind
            await protectedSessionStorage.DeleteAsync(SessionConstants.Investigation);
        }
    }
}