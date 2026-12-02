using FloodOnlineReportingTool.Database.Models.Flood;
using FloodOnlineReportingTool.Database.Models.Investigate;
using FloodOnlineReportingTool.Database.Models.Status;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Public.Models;
using FloodOnlineReportingTool.Public.Models.FloodReport.Investigation;
using FloodOnlineReportingTool.Public.Models.Order;
using GdsBlazorComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Components.Web;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Investigation;

[Authorize]
public partial class PeakDepthsPage(
    ILogger<PeakDepthsPage> logger,
    ProtectedSessionStorage protectedSessionStorage,
    NavigationManager navigationManager
) : IAsyncDisposable
{
    private PeakDepthsViewModel Model { get; set; } = default!;
    private bool _showPeakDepthForm = false;
    public string Title { get; set; } = InvestigationPages.PeakDepthsPage.Title;

    [SupplyParameterFromQuery]
    private bool FromSummary { get; set; }

    private PageInfo NextPage => FromSummary
        ? InvestigationPages.Summary
        : InvestigationPages.ServiceImpact;
    private PageInfo? PreviousPage;

    public bool IsEditing = false;
    private EditContext _editContext = default!;
    private readonly CancellationTokenSource _cts = new();
    private bool _isLoading = true;

    private PeakDepthDetailsViewModel PeakDepthModel = new();

    private PeakDepthDetailsViewModel? _editingOriginal;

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

    protected override async Task OnInitializedAsync()
    {
        if (Model is null)
        {
            // Setup model and edit context
            Model ??= new();
            _editContext = new(Model);
            _editContext.SetFieldCssClassProvider(new GdsFieldCssClassProvider());
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            // Set any previously entered data
            var investigation = await GetInvestigation();
            
            PreviousPage = investigation.WarningSources.Contains(FloodMitigationIds.FloodlineWarning)
                ? InvestigationPages.Floodline
                : InvestigationPages.WarningSources;

            Model.PeakDepths = investigation.InvestigationPeakDepths?
                .Select(peakDepth => new PeakDepthDetailsViewModel
                {
                    DepthLocation = peakDepth.DepthLocation,
                    PeakCentimetresText = peakDepth.PeakCentimetres?.ToString(System.Globalization.CultureInfo.CurrentCulture),
                    IsPeakDepthKnownId = peakDepth.IsPeakDepthKnownId,
                })
                .ToList()
                ?? [];

            logger.LogInformation("Number of peak depths: {NumberOfDepths}",Model.PeakDepths.Count);

            _isLoading = false;
            StateHasChanged();
        }
    }

    private void BeginAddPeakDepth(MouseEventArgs _)
    {
        PeakDepthModel = new PeakDepthDetailsViewModel();
        IsEditing = false;
        _showPeakDepthForm = true;
    }

    private void BeginEditPeakDepth(PeakDepthDetailsViewModel peakDepth)
    {
        _editingOriginal = peakDepth;

        PeakDepthModel = new PeakDepthDetailsViewModel()
        {
                DepthLocation = peakDepth.DepthLocation,
                PeakCentimetresText = peakDepth.PeakCentimetresText,
                IsPeakDepthKnownId = peakDepth.IsPeakDepthKnownId
        };
        IsEditing = true;
        _showPeakDepthForm = true;
    }   

    private Task SaveEditedPeakDepth(PeakDepthDetailsViewModel updatedPeakDepth)
    {
        ArgumentNullException.ThrowIfNull(updatedPeakDepth);

        if (_editingOriginal != null)
        {
            _editingOriginal.DepthLocation = updatedPeakDepth.DepthLocation;
            _editingOriginal.PeakCentimetresText = updatedPeakDepth.PeakCentimetresText;
            _editingOriginal.IsPeakDepthKnownId = updatedPeakDepth.IsPeakDepthKnownId;
        }
        _showPeakDepthForm = false;
        IsEditing = false;
        PeakDepthModel = new PeakDepthDetailsViewModel();
        return Task.CompletedTask;
    }

    private Task SaveAddedPeakDepth(PeakDepthDetailsViewModel peakDepth)
    {
        peakDepth.IsPeakDepthKnownId = RecordStatusIds.Yes;
        Model.PeakDepths.Add(peakDepth);
        _showPeakDepthForm = false;
        PeakDepthModel = new PeakDepthDetailsViewModel();
        return Task.CompletedTask;
    }

    private Task RemovePeakDepth(PeakDepthDetailsViewModel peakDepth)
    {
        //Model.Remove(peakDepth);
        return Task.CompletedTask;
    }
    private async Task<InvestigationDto> GetInvestigation()
    {
        var data = await protectedSessionStorage.GetAsync<InvestigationDto>(SessionConstants.Investigation);
        if (data.Success)
        {
            if (data.Value != null)
            {
                return data.Value;
            }
        }

        logger.LogWarning("Investigation was not found in the protected storage.");
        return new InvestigationDto();
    }

    protected async Task OnContinue()
    {
        var investigation = await GetInvestigation();
        var updatedPeakDepths = Model.PeakDepths.Select(peakDepth => new InvestigationPeakDepth
        {
            IsPeakDepthKnownId = peakDepth.IsPeakDepthKnownId ?? RecordStatusIds.Yes,
            DepthLocation = peakDepth.DepthLocation ?? string.Empty,
            PeakCentimetres = peakDepth.PeakCentimetres,
        }).ToList();

        var updatedInvestigation = investigation with
        {
            InvestigationPeakDepths = updatedPeakDepths,
        };

        await protectedSessionStorage.SetAsync(SessionConstants.Investigation, updatedInvestigation);
        navigationManager.NavigateTo(NextPage.Url);
    }
}