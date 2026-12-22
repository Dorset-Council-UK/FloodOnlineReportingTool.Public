using FloodOnlineReportingTool.Database.Models.Eligibility;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Public.Models.FloodReport.Overview;
using FloodOnlineReportingTool.Public.Models.Order;
using FloodOnlineReportingTool.Public.Options;
using GdsBlazorComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Overview;

[Authorize]
public partial class Update(
    ILogger<Update> logger,
    NavigationManager navigationManager,
    IEligibilityCheckRepository eligibilityCheckRepository,
    IFloodReportSourceRepository floodReportSourceRepository,
    IOptions<PublicOptions> options
) : IPageOrder, IAsyncDisposable
{
    // Page order properties
    public string Title { get; set; } = FloodReportPages.Update.Title;
    public IReadOnlyCollection<GdsBreadcrumb> Breadcrumbs { get; set; } = [
        GeneralPages.Home.ToGdsBreadcrumb(),
        FloodReportPages.Overview.ToGdsBreadcrumb(),
    ];

    [Parameter]
    public Guid EligibilityCheckId { get; set; }

    [CascadingParameter]
    public Task<AuthenticationState>? AuthenticationState { get; set; }

    private UpdateModel? _updateModel;
    private EditContext _editContext = default!;
    private ValidationMessageStore _messageStore = default!;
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
        }

        GC.SuppressFinalize(this);
    }

    protected override async Task OnInitializedAsync()
    {
        // Setup model and edit context
        if (_updateModel == null)
        {
            _updateModel = await GetUpdateModel();

            if (_updateModel != null)
            {
                _editContext = new(_updateModel);
                _editContext.SetFieldCssClassProvider(new GdsFieldCssClassProvider());
                _messageStore = new(_editContext);
            }
        }
    }

    private async Task OnSubmit()
    {
        _messageStore.Clear();

        var isValid = await _editContext.ValidateAsync(_cts.Token);
        if (isValid)
        {
            await UpdateFloodReportSource();
        }
    }

    private async Task UpdateFloodReportSource()
    {
        if (_updateModel is null)
        {
            logger.LogError("Update model was null. Cannot update flood report source.");
        }

        string? userId = null;
        if (AuthenticationState is not null)
        {
            var authState = await AuthenticationState;
            userId = authState.User.UserId;
        }
        if (userId is null)
        {
            logger.LogError("User ID was not found.");
        }

        if (_updateModel is null || userId is null)
        {
            logger.LogError("Could not update flood report source due to missing information.");
            _messageStore.Add(_editContext.Field(nameof(_updateModel.UprnText)), "There was a problem updating the flood report. Please try again but if this issue happens again then please report a bug.");
            _editContext.NotifyValidationStateChanged();
            return;
        }

        logger.LogDebug("Updating flood report source");
        var viewBaseUri = navigationManager.ToAbsoluteUri($"{FloodReportPages.Details.Url}/");
        var status = Guid.Empty; // TODO: Decide what status is used when updating a flood report source from the overview page
        var updateResult = await floodReportSourceRepository.Update(userId, EligibilityCheckId, _updateModel.ToDto(), status, viewBaseUri, options.Value.Customer, _cts.Token);
        if (!updateResult.IsSuccess)
        {
            var errorField = _editContext.Field(nameof(_updateModel.UprnText));
            _messageStore.Add(errorField, $"There was a problem updating the flood report. Please try again but if this issue happens again then please report a bug.");
            foreach (var error in updateResult.Errors)
            {
                logger.LogError("Error updating flood report source: {Error}", error);
                _messageStore.Add(errorField, error);
            }
            _editContext.NotifyValidationStateChanged();
            return;
        }

        logger.LogInformation("Eligibility check updated successfully for user");
        navigationManager.NavigateTo(FloodReportPages.Overview.Url);
    }

    private async Task<UpdateModel?> GetUpdateModel()
    {
        if (AuthenticationState is not null)
        {
            var authState = await AuthenticationState;
            var userId = authState.User.UserId;
            if (userId is not null)
            {
                EligibilityCheck? eligibilityCheck = await eligibilityCheckRepository.ReportedByUser(userId, EligibilityCheckId, _cts.Token);
                if (eligibilityCheck is not null)
                {
                    return eligibilityCheck.ToUpdateModel();
                }
            }
        }

        return null;
    }
}
