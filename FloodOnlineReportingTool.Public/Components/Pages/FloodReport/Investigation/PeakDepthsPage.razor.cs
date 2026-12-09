using System.Globalization;
using FloodOnlineReportingTool.Database.Models.Flood;
using FloodOnlineReportingTool.Database.Models.Investigate;
using FloodOnlineReportingTool.Database.Models.Status;
using FloodOnlineReportingTool.Public.Models;
using FloodOnlineReportingTool.Public.Models.FloodReport.Investigation;
using FloodOnlineReportingTool.Public.Models.Order;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Investigation;

[Authorize]
public partial class PeakDepthsPage(
    ILogger<PeakDepthsPage> logger,
    ProtectedSessionStorage protectedSessionStorage,
    NavigationManager navigationManager
) : IAsyncDisposable
{
    private readonly PeakDepthsViewModel _model = new();
    private readonly CancellationTokenSource _cts = new();

    private PeakDepthDetailsViewModel? _activeItem;
    private PeakDepthDetailsViewModel? _editingTarget;
    private bool _isFormOpen;
    private bool _isEditing;
    private bool _isLoading = true;
    private bool _disposed;

    public string Title { get; set; } = InvestigationPages.PeakDepthsPage.Title;

    [SupplyParameterFromQuery]
    private bool FromSummary { get; set; }

    private PageInfo NextPage => FromSummary
        ? InvestigationPages.Summary
        : InvestigationPages.ServiceImpact;

    private PageInfo? PreviousPage { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || _disposed)
        {
            return;
        }

        var investigation = await GetInvestigationAsync();

        PreviousPage = investigation.WarningSources.Contains(FloodMitigationIds.FloodlineWarning)
            ? InvestigationPages.Floodline
            : InvestigationPages.WarningSources;

        _model.PeakDepths = investigation.InvestigationPeakDepths?
            .Select(depth => new PeakDepthDetailsViewModel
            {
                DepthLocation = depth.DepthLocation,
                PeakCentimetresText = depth.PeakCentimetres?.ToString(CultureInfo.CurrentCulture),
                IsPeakDepthKnownId = depth.IsPeakDepthKnownId
            })
            .ToList() ?? [];

        logger.LogInformation("Loaded {DepthCount} peak depths.", _model.PeakDepths.Count);

        _isLoading = false;
        await InvokeAsync(StateHasChanged);
    }

    private void BeginAddPeakDepth()
    {
        _editingTarget = null;
        _activeItem = null;
        _isEditing = false;
        _isFormOpen = true;
    }

    private void BeginEditPeakDepth(PeakDepthDetailsViewModel item)
    {
        _editingTarget = item;
        _activeItem = new PeakDepthDetailsViewModel
        {
            DepthLocation = item.DepthLocation,
            PeakCentimetresText = item.PeakCentimetresText,
            IsPeakDepthKnownId = item.IsPeakDepthKnownId
        };
        _isEditing = true;
        _isFormOpen = true;
    }

    private Task SavePeakDepth(PeakDepthDetailsViewModel savedItem)
    {
        ArgumentNullException.ThrowIfNull(savedItem);

        if (_isEditing && _editingTarget is not null)
        {
            _editingTarget.DepthLocation = savedItem.DepthLocation;
            _editingTarget.PeakCentimetresText = savedItem.PeakCentimetresText;
            _editingTarget.IsPeakDepthKnownId = savedItem.IsPeakDepthKnownId;
        }
        else
        {
            _model.PeakDepths.Add(savedItem);
        }

        CloseForm();
        return Task.CompletedTask;
    }

    private void RemovePeakDepth(PeakDepthDetailsViewModel item)
    {
        if (ReferenceEquals(_editingTarget, item))
        {
            CloseForm();
        }

        _model.PeakDepths.Remove(item);
    }

    private void CloseForm()
    {
        _isFormOpen = false;
        _isEditing = false;
        _activeItem = null;
        _editingTarget = null;
    }

    private async Task<InvestigationDto> GetInvestigationAsync()
    {
        try
        {
            var result = await protectedSessionStorage.GetAsync<InvestigationDto>(SessionConstants.Investigation);
            if (result.Success && result.Value is not null)
            {
                return result.Value;
            }
        }
        catch (OperationCanceledException) when (_cts.IsCancellationRequested)
        {
            // Component is disposing.
        }

        logger.LogWarning("Investigation was not found in protected session storage.");
        return new InvestigationDto();
    }

    protected async Task OnContinue()
    {
        if (_disposed)
        {
            return;
        }

        var investigation = await GetInvestigationAsync();

        var updatedPeakDepths = _model.PeakDepths.Select(depth => new InvestigationPeakDepth
        {
            IsPeakDepthKnownId = depth.IsPeakDepthKnownId ?? RecordStatusIds.Yes,
            DepthLocation = depth.DepthLocation ?? string.Empty,
            PeakCentimetres = depth.PeakCentimetres
        }).ToList();

        var updatedInvestigation = investigation with
        {
            InvestigationPeakDepths = updatedPeakDepths
        };

        await protectedSessionStorage.SetAsync(SessionConstants.Investigation, updatedInvestigation);
        navigationManager.NavigateTo(NextPage.Url);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        try
        {
            await _cts.CancelAsync();
        }
        catch (ObjectDisposedException)
        {
            // Already disposed.
        }
        finally
        {
            _cts.Dispose();
        }

        GC.SuppressFinalize(this);
    }
}