using FloodOnlineReportingTool.Database.Models.Eligibility;
using FloodOnlineReportingTool.Database.Models.Flood;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Public.Models;
using FloodOnlineReportingTool.Public.Models.FloodReport.Create;
using FloodOnlineReportingTool.Public.Models.Order;
using GdsBlazorComponents;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Create;

public partial class PropertyType(
    ILogger<PropertyType> logger,
    ICommonRepository commonRepository,
    ProtectedSessionStorage protectedSessionStorage,
    NavigationManager navigationManager
) : IAsyncDisposable
{
    // Page order properties
    public string Title { get; set; } = FloodReportCreatePages.PropertyType.Title;

    [SupplyParameterFromQuery]
    private bool FromSummary { get; set; }
    private PageInfo NextPage => FromSummary
        ? FloodReportCreatePages.Summary
        : FloodReportCreatePages.FloodAreas;
    private PageInfo PreviousPage => FromSummary
        ? FloodReportCreatePages.Summary
        : Model.IsAddress ? FloodReportCreatePages.Address : FloodReportCreatePages.Location;

    private Models.FloodReport.Create.PropertyType Model { get; set; } = default!;

    private EditContext _editContext = default!;
    private ValidationMessageStore _validationMessageStore = default!;
    private readonly CancellationTokenSource _cts = new();
    private bool _isLoading = true;
    private string? _addressPreview;
    private string? _classification;
    private IList<FloodImpact> _propertyTypes = [];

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
        if (Model is null)
        {
            Model = new();
            _editContext = new(Model);
            _editContext.SetFieldCssClassProvider(new GdsFieldCssClassProvider());
            _validationMessageStore = new(_editContext);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            // load data from database
            _propertyTypes = await commonRepository.GetFloodImpactsByCategory(FloodImpactCategory.PropertyType, _cts.Token);
            ValidatePropertyTypes();

            // Set any previously entered data
            var eligibilityCheck = await GetEligibilityCheck();
            var createExtraData = await GetCreateExtraData();

            _addressPreview = eligibilityCheck.LocationDesc;
            _classification = Classification(createExtraData.PrimaryClassification, createExtraData.SecondaryClassification);

            Model.Property = GetPropertyType(createExtraData);
            Model.IsAddress = eligibilityCheck.IsAddress;

            var organisations = await commonRepository.GetResponsibleOrganisations(eligibilityCheck.Easting, eligibilityCheck.Northing, _cts.Token);
            Model.ResponsibleOrganisations = organisations.AsReadOnly();

            _isLoading = false;
            StateHasChanged();   
        }
    }

    private async Task OnSubmit()
    {
        _validationMessageStore.Clear();

        var propertyTypesAreValid = ValidatePropertyTypes();
        var isValid = propertyTypesAreValid && await _editContext.ValidateAsync(_cts.Token);
        if (isValid)
        {
            await OnValidSubmit();
        }
    }

    /// <summary>
    /// Check that the property types have been loaded from the database. If not then add a Blazor error message.
    /// </summary>
    private bool ValidatePropertyTypes()
    {
        if (_propertyTypes.Count == 0)
        {
            logger.LogWarning("No property types were found in the database.");
            var fieldIdentifier = _editContext.Field(nameof(Model.Property));
            _validationMessageStore.Add(fieldIdentifier, "The property types are missing, please refresh and try again. If this message continues to appear please raise a bug report.");
            _editContext.NotifyValidationStateChanged();

            return false;
        }

        return true;
    }

    private async Task OnValidSubmit()
    {
        // Save the selected property type
        var createExtraData = await GetCreateExtraData();
        var updatedExtraData = createExtraData with
        {
            PropertyType = Model.Property,
        };
        await protectedSessionStorage.SetAsync(SessionConstants.EligibilityCheck_ExtraData, updatedExtraData);

        // Go to the next page or back to the summary
        navigationManager.NavigateTo(NextPage.Url);
    }

    private static string Classification(ReadOnlySpan<char> primaryClassification, ReadOnlySpan<char> secondaryClassification)
    {
        var hasPrimary = !primaryClassification.IsEmpty && !primaryClassification.IsWhiteSpace();
        var hasSecondary = !secondaryClassification.IsEmpty && !secondaryClassification.IsWhiteSpace();

        if (hasPrimary && hasSecondary)
        {
            return string.Concat(primaryClassification, " and ", secondaryClassification);
        }

        if (hasPrimary)
        {
            return primaryClassification.ToString();
        }

        if (hasSecondary)
        {
            return secondaryClassification.ToString();
        }

        return string.Empty;
    }

    private async Task<EligibilityCheckDto> GetEligibilityCheck()
    {
        var data = await protectedSessionStorage.GetAsync<EligibilityCheckDto>(SessionConstants.EligibilityCheck);
        if (data.Success)
        {
            if (data.Value != null)
            {
                return data.Value;
            }
        }

        logger.LogWarning("Eligibility Check was not found in the protected storage.");
        return new EligibilityCheckDto();
    }

    private async Task<ExtraData> GetCreateExtraData()
    {
        var data = await protectedSessionStorage.GetAsync<ExtraData>(SessionConstants.EligibilityCheck_ExtraData);
        if (data.Success)
        {
            if (data.Value != null)
            {
                return data.Value;
            }
        }

        logger.LogDebug("Eligibility Check > Extra Data was not found in the protected storage.");
        return new();
    }

    /// <summary>
    /// Work out the property type. The priority is as follows: previously stored value, primary classification, 'other'.
    /// </summary>
    private Guid? GetPropertyType(ExtraData createExtraData)
    {
        // previously stored value
        if (createExtraData.PropertyType != null)
        {
            return createExtraData.PropertyType;
        }

        // Use the primary classification to find the flood impact
        if (createExtraData.PrimaryClassification != null)
        {
            Guid? propertyType = _propertyTypes
                .Where(o => o.TypeName != null && o.TypeName.Equals(createExtraData.PrimaryClassification, StringComparison.CurrentCultureIgnoreCase))
                .Select(o => o.Id)
                .FirstOrDefault();
            if (propertyType != null)
            {
                return propertyType.Value;
            }

            // didn't find a match, so return the 'other' property type
            return FloodImpactIds.PropertyTypeOther;
        }

        return null;
    }
}
