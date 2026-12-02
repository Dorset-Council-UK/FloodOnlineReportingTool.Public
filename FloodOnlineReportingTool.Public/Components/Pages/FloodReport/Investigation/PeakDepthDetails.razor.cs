using FloodOnlineReportingTool.Public.Models.FloodReport.Investigation;
using GdsBlazorComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Investigation;

[Authorize]
public partial class PeakDepthDetails
{
    // Page order properties
    [Parameter]
    public EventCallback<PeakDepthDetailsViewModel> OnAdd { get; set; }

    [Parameter]
    public EventCallback<PeakDepthDetailsViewModel> OnEdit { get; set; }

    [Parameter]
    public bool Editing { get; set; }

    [Parameter]
    public PeakDepthDetailsViewModel? Item { get; set; }

    private PeakDepthDetailsViewModel Model { get; set; } = default!;

    private EditContext _editContext = default!;

    protected override void OnInitialized()
    {
        if (Item is not null)
        {
            Model = new PeakDepthDetailsViewModel
            {
                DepthLocation = Item.DepthLocation,
                IsPeakDepthKnownId = Item.IsPeakDepthKnownId,
                PeakCentimetresText = Item.PeakCentimetresText
            };
        }
        else
        {
            Model = new PeakDepthDetailsViewModel
            {
                IsPeakDepthKnownId = Database.Models.Status.RecordStatusIds.No
            };
        }

        _editContext = new EditContext(Model);
        _editContext.SetFieldCssClassProvider(new GdsFieldCssClassProvider());

        _editContext.OnFieldChanged += (_, e) =>
        {
            Console.WriteLine(
                $"FieldChanged: {e.FieldIdentifier.FieldName}");
        };
    }

    private void RadioClicked()
    {
        Console.WriteLine("RADIO CLICK");
        Console.WriteLine($"Radio Value Before: {Model.IsPeakDepthKnownId}");
    }


    protected override bool ShouldRender()
    {
        Console.WriteLine("ShouldRender");
        return true;
    }

    protected override void OnAfterRender(bool firstRender)
    {
        Console.WriteLine("AfterRender");
    }

    protected override void OnParametersSet()
    {
        Console.WriteLine("OnParametersSet");
    }
    //protected override void OnParametersSet()
    //{
    //    if (Item is not null)
    //    {
    //        Model = new PeakDepthDetailsViewModel
    //        {
    //            DepthLocation = Item.DepthLocation,
    //            IsPeakDepthKnownId = Item.IsPeakDepthKnownId,
    //            PeakCentimetresText = Item.PeakCentimetresText
    //        };
    //    }
    //    else
    //    {
    //        Model = new PeakDepthDetailsViewModel
    //        {
    //            IsPeakDepthKnownId = Database.Models.Status.RecordStatusIds.No
    //        };
    //    }
    //    _editContext = new EditContext(Model);
    //    _editContext.SetFieldCssClassProvider(new GdsFieldCssClassProvider());
    //}

    private async Task OnValidSubmit()
    {
        await OnAdd.InvokeAsync(Model);

        //if (Editing)
        //{
        //    await OnEdit.InvokeAsync(Model);
        //} else
        //{
        //    await OnAdd.InvokeAsync(Model);
        //}

        Model = new PeakDepthDetailsViewModel();
    }
    

    private async Task OnInvalidSubmit()
    {
        Console.WriteLine("INVALID");

        Console.WriteLine($"DepthLocation: [{Model.DepthLocation}]");
        Console.WriteLine($"PeakCentimetresText: [{Model.PeakCentimetresText}]");
        Console.WriteLine($"IsPeakDepthKnownId: [{Model.IsPeakDepthKnownId}]");

        foreach (var message in _editContext.GetValidationMessages())
        {
            Console.WriteLine(message);
        }
    }
}
