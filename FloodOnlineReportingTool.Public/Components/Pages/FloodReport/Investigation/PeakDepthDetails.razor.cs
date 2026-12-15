using FloodOnlineReportingTool.Database.Models.Status;
using FloodOnlineReportingTool.Public.Models.FloodReport.Investigation;
using GdsBlazorComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Investigation;

[Authorize]
public partial class PeakDepthDetails : IDisposable
{
    [Parameter]
    public PeakDepthDetailsViewModel? Item { get; set; }

    [Parameter]
    public bool Editing { get; set; }

    [Parameter]
    public EventCallback<PeakDepthDetailsViewModel> OnSave { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    private PeakDepthDetailsViewModel _draft = new();
    private EditContext _editContext = default!;
    private PeakDepthDetailsViewModel? _lastSourceItem;
    private bool _lastEditingState;
    private bool _initialized;

    protected override void OnParametersSet()
    {
        if (!_initialized || !ReferenceEquals(Item, _lastSourceItem) || Editing != _lastEditingState)
        {
            ResetDraftFromParameters();
            _lastSourceItem = Item;
            _lastEditingState = Editing;
            _initialized = true;
        }
    }

    private void ResetDraftFromParameters()
    {
        _draft = Item is not null
            ? new PeakDepthDetailsViewModel
            {
                DepthLocation = Item.DepthLocation,
                PeakCentimetresText = Item.PeakCentimetresText,
                IsPeakDepthKnownId = Item.IsPeakDepthKnownId
            }
            : new PeakDepthDetailsViewModel
            {
                IsPeakDepthKnownId = RecordStatusIds.No
            };

        DetachEditContext();
        _editContext = new EditContext(_draft);
        _editContext.SetFieldCssClassProvider(new GdsFieldCssClassProvider());
        _editContext.OnFieldChanged += HandleFieldChanged;
    }

    private void HandleFieldChanged(object? sender, FieldChangedEventArgs e)
    {
        if (e.FieldIdentifier.FieldName == nameof(PeakDepthDetailsViewModel.IsPeakDepthKnownId)
            && _draft.IsPeakDepthKnownId == RecordStatusIds.No)
        {
            _draft.PeakCentimetresText = null;
        }
    }

    private async Task HandleValidSubmit()
    {
        var result = new PeakDepthDetailsViewModel
        {
            DepthLocation = _draft.DepthLocation?.Trim(),
            PeakCentimetresText = _draft.IsPeakDepthKnownId == RecordStatusIds.Yes
                ? _draft.PeakCentimetresText?.Trim()
                : null,
            IsPeakDepthKnownId = _draft.IsPeakDepthKnownId ?? RecordStatusIds.Yes
        };

        await OnSave.InvokeAsync(result);
    }

    private Task HandleCancel() => OnCancel.InvokeAsync();

    private void DetachEditContext()
    {
        if (_editContext is not null)
        {
            _editContext.OnFieldChanged -= HandleFieldChanged;
        }
    }

    public void Dispose()
    {
        DetachEditContext();
        GC.SuppressFinalize(this);
    }
}