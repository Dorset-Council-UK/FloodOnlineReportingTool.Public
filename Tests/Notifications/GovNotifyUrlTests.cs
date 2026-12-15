using System.Net;
using System.Text;
using System.Text.Json;
using FloodOnlineReportingTool.Database.Options;
using FloodOnlineReportingTool.Public.Options;
using FloodOnlineReportingTool.Public.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Notify.Client;
using NSubstitute;

namespace Tests.Notifications;

public class GovNotifyUrlTests
{
    private const string ApiKey = "test-00000000-0000-0000-0000-000000000001-00000000-0000-0000-0000-000000000002";

    [Theory]
    [InlineData("report-flooding", "https://example.com/report-flooding/")]
    [InlineData("", "https://example.com/")]
    public async Task Notifications_UseConfiguredGisBaseUrlAndPath(string pathBase, string expectedBase)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["GIS:BaseUrl"] = "https://example.com/",
            ["GIS:PathBase"] = pathBase,
            ["GovNotify:ApiKey"] = ApiKey,
            ["GovNotify:Templates:ReportSubmitted"] = "00000000-0000-0000-0000-000000000003",
            ["GovNotify:Templates:ReportSubmittedCopy"] = "00000000-0000-0000-0000-000000000004",
            ["GovNotify:Templates:RequestFullReport"] = "00000000-0000-0000-0000-000000000005",
        });
        builder.AddGISOptions();
        using var host = builder.Build();
        await host.StartAsync(TestContext.Current.CancellationToken);
        var options = host.Services.GetRequiredService<IOptions<GISOptions>>();
        var govOptions = builder.Configuration.GetSection("GovNotify").Get<GovNotifyOptions>()!;
        var handler = new CaptureHandler();
        using var httpClient = new HttpClient(handler);
        var sender = new GovNotifyEmailSender(NullLogger<GovNotifyEmailSender>.Instance, Options.Create(govOptions), options,
            Substitute.For<IWebHostEnvironment>(), new NotificationClient(new HttpClientWrapper(httpClient), ApiKey),
            Substitute.For<AuthenticationStateProvider>());
        var date = new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);
        var id = Guid.Parse("00000000-0000-0000-0000-000000000006");

        await sender.SendReportSubmittedNotification(true, true, "REF 123", "owner", "Name", "person@example.com", "Location", 1, 2, date);
        await sender.SendReportSubmittedCopyNotification("REF 123", "owner", "Name", "person@example.com", "Location", 1, 2, date);
        await sender.SendInvestigationRequestNotification("REF 123", "Name", "person@example.com", id, date);

        Assert.Equal(3, handler.Bodies.Count);
        using var submitted = JsonDocument.Parse(handler.Bodies[0]);
        using var copy = JsonDocument.Parse(handler.Bodies[1]);
        using var investigation = JsonDocument.Parse(handler.Bodies[2]);
        var expectedEditUrl = $"[edit your report]({expectedBase}floodreport/overview/details/REF%20123)";
        Assert.Equal(expectedEditUrl, submitted.RootElement.GetProperty("personalisation").GetProperty("edit_url").GetString());
        Assert.Equal(expectedEditUrl, copy.RootElement.GetProperty("personalisation").GetProperty("edit_url").GetString());
        Assert.Equal($"[Tell us more about the flood]({expectedBase}floodreport/investigation/{id:D})", investigation.RootElement.GetProperty("personalisation").GetProperty("investigation_url").GetString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("http://example.com/")]
    [InlineData("https://example.com/path")]
    [InlineData("https://example.com/?query=1")]
    [InlineData("https://example.com/#fragment")]
    public async Task GisOptions_RejectsMissingOrInvalidBaseUrlAtStartup(string? baseUrl)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["GIS:BaseUrl"] = baseUrl,
            ["GIS:PathBase"] = "report-flooding",
            ["PublicSite:BaseUrl"] = "https://old-setting.example/",
        });
        builder.AddGISOptions();
        using var host = builder.Build();

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));
        Assert.Contains("GIS:BaseUrl", exception.Message, StringComparison.Ordinal);
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent("{\"id\":\"notification-id\"}", Encoding.UTF8, "application/json"),
            };
        }
    }
}
