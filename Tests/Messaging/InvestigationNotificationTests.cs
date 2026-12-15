using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using FloodOnlineReportingTool.Database.DbContexts;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Database.Services;
using Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Tests.Messaging;

public class InvestigationNotificationTests
{
    private static Dictionary<string, string?> ConfigurationValues() => new(StringComparer.OrdinalIgnoreCase)
    {
        ["GovNotify:ApiKey"] = "test-00000000-0000-0000-0000-000000000001-00000000-0000-0000-0000-000000000002",
        ["GovNotify:Templates:RequestFullReport"] = "00000000-0000-0000-0000-000000000003",
        ["PublicSite:BaseUrl"] = "https://example.com/",
        ["GIS:PathBase"] = "report-flooding",
        ["DownstreamApis:BoundaryApi:BaseUrl"] = "https://boundary.example.com/",
        ["DownstreamApis:BoundaryApi:ApiKey"] = "test-key",
        ["DownstreamApis:BoundaryApi:GetCountyPathTemplate"] = "county?x={x}&y={y}",
    };

    [Fact]
    public void AddMessagingServices_ResolvesFloodReportRepositoryInScope()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(ConfigurationValues());
        builder.Services.AddMessagingServices(builder.Configuration);
        builder.Services.AddDbContextFactory<PublicDbContext>(options => options.UseNpgsql("Host=localhost;Database=test;Username=test;Password=test"));
        using var host = builder.Build();
        using var scope = host.Services.CreateScope();

        Assert.IsType<FloodReportSourceRepository>(scope.ServiceProvider.GetRequiredService<IFloodReportSourceRepository>());
        Assert.IsType<InvestigationRequestEmailSender>(scope.ServiceProvider.GetRequiredService<IInvestigationRequestEmailSender>());
    }

    [Theory]
    [InlineData("GovNotify:ApiKey", "")]
    [InlineData("GovNotify:Templates:RequestFullReport", "")]
    [InlineData("PublicSite:BaseUrl", "http://example.com/")]
    [InlineData("PublicSite:BaseUrl", "https://example.com/path")]
    public void AddMessagingServices_RejectsMissingOrInvalidNotificationConfiguration(string key, string value)
    {
        var values = ConfigurationValues();
        values[key] = value;
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddMessagingServices(configuration));
    }

    [Theory]
    [InlineData("report-flooding", "https://example.com/report-flooding/floodreport/investigation/", "Development", true)]
    [InlineData("", "https://example.com/floodreport/investigation/", "Production", false)]
    public async Task SendInvestigationRequestNotification_SendsExpectedTemplateAndPersonalisation(string pathBase, string expectedUrl, string environment, bool fromDevelopment)
    {
        var values = ConfigurationValues();
        values["GIS:PathBase"] = pathBase;
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = environment });
        builder.Configuration.AddInMemoryCollection(values);
        builder.Services.AddMessagingServices(builder.Configuration);
        builder.Services.AddDbContextFactory<PublicDbContext>(options => options.UseNpgsql("Host=localhost;Database=test;Username=test;Password=test"));
        var handler = new CaptureHandler();
        builder.Services.AddHttpClient("GovNotifyClient").ConfigurePrimaryHttpMessageHandler(() => handler);
        using var host = builder.Build();
        using var scope = host.Services.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<IInvestigationRequestEmailSender>();
        var id = Guid.Parse("00000000-0000-0000-0000-000000000004");
        var date = new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);

        var result = await sender.SendInvestigationRequestNotification("REF-123", "Name", "person@example.com", id, date);

        Assert.Equal("notification-id", result);
        using var json = JsonDocument.Parse(Assert.IsType<string>(handler.Body));
        var payload = json.RootElement;
        Assert.Equal("person@example.com", payload.GetProperty("email_address").GetString());
        Assert.Equal(values["GovNotify:Templates:RequestFullReport"], payload.GetProperty("template_id").GetString());
        var personalisation = payload.GetProperty("personalisation");
        Assert.Equal(fromDevelopment, personalisation.GetProperty("from_development").GetBoolean());
        Assert.Equal("Name", personalisation.GetProperty("display_name").GetString());
        Assert.Equal("person@example.com", personalisation.GetProperty("contactEmail").GetString());
        Assert.Equal("REF-123", personalisation.GetProperty("record_reference").GetString());
        Assert.Equal($"[Tell us more about the flood]({expectedUrl}{id:D})", personalisation.GetProperty("investigation_url").GetString());
        Assert.Equal(date.ToString("d MMMM yyyy", CultureInfo.CurrentCulture), personalisation.GetProperty("report_date").GetString());
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent("{\"id\":\"notification-id\"}", Encoding.UTF8, "application/json"),
            };
        }
    }
}
