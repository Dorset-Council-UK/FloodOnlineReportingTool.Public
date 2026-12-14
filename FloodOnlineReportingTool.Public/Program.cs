using FloodOnlineReportingTool.Database.Compliance;
using FloodOnlineReportingTool.Database.Options;
using FloodOnlineReportingTool.Public.Endpoints;
using FloodOnlineReportingTool.Public.Models.Order;
using FloodOnlineReportingTool.Public.Options;
using FloodOnlineReportingTool.Public.Services;
using FluentValidation;
using Microsoft.Identity.Web;

var builder = WebApplication.CreateBuilder(args);

var assembly = typeof(Program).Assembly;

// Add Aspire service defaults
builder.AddServiceDefaults();

// Configure Key Vault access
builder.AddKeyVaults();

// Configure all the options.
var gisOptions = builder.AddOptions_Required<GISOptions>(GISOptions.SectionName);
var azureBlobStorageOptions = builder.AddOptions_Required<AzureBlobStorageOptions>(AzureBlobStorageOptions.SectionName);
builder.Services.AddOptions<PublicSiteOptions>()
    .Bind(builder.Configuration.GetRequiredSection(PublicSiteOptions.SectionName))
    .Validate(options => options.BaseUrl is { IsAbsoluteUri: true } url
        && url.Scheme == Uri.UriSchemeHttps && url.PathAndQuery == "/" && url.Fragment == "",
        "PublicSite:BaseUrl must be an HTTPS host URL without a path, query string or fragment.")
    .ValidateOnStart();

// Configure authentication 
var identityOptions = builder.AddOptions_Required<MicrosoftIdentityOptions>(Constants.AzureAd);
builder.AddAuthentication();
builder.Services.AddScoped<SessionStateService>();
builder.Services.AddScoped<SubscriptionInvitationService>();
builder.Services.AddScoped<IBlobStorageService, BlobStorageService>();

builder.AddGovNotify();

// Configure API versioning and OpenAPI
builder.Services.AddFloodReportingVersioning();
builder.Services.AddFloodReportingOpenApi(identityOptions);

// Configure logging
builder.Services.AddRedaction(x =>
{
    // Configure erasing redactor for personal data
    x.SetRedactor<StarRedactor>(PersonalDataClassifications.Pii);
});
builder.Logging.EnableRedaction();

// Add Blazor services
builder.Services
    .AddRazorComponents()
    .AddInteractiveServerComponents();

// Add the databases
builder
    .AddFloodReportingDatabase()
    .AddFloodReportingDatabaseServices();

builder.Services.AddBoundaryApi(builder.Configuration);

// Add project related health checks
builder.AddFloodReportingHealthChecks();

// Add all the validation rules
builder.Services.AddValidatorsFromAssembly(assembly);

builder.Services.AddScoped<ITestService, TestService>();

var app = builder.Build();

app.UsePathBase($"/{gisOptions.PathBase}");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.MapOpenApi();
    app.UseScalar(identityOptions);
    app.UseSwagger(identityOptions);
}
else
{
    app.UseExceptionHandler($"/{GeneralPages.Error.Url}", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.MapDefaultEndpoints();
app.UseRouting();
app.UseAntiforgery();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorComponents<FloodOnlineReportingTool.Public.Components.App>()
   .AddInteractiveServerRenderMode();
app.MapAuthenticationEndpoints();

app.MapGet("api/media/{floodReportSourceId:guid}", MediaEndpoints.GetMedia)
    .WithTags("Media")
    .WithDisplayName("Get media by URL")
    .RequireAuthorization();

await app.RunAsync();
