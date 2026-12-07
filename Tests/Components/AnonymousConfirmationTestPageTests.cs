using FloodOnlineReportingTool.Database.Models.Eligibility;
using FloodOnlineReportingTool.Database.Models.Flood;
using FloodOnlineReportingTool.Database.Models.ResultModels;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Database.Services;
using FloodOnlineReportingTool.Public.Components.Pages;
using FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Create;
using FloodOnlineReportingTool.Public.Options;
using FloodOnlineReportingTool.Public.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using NSubstitute;

namespace Tests.Components;

public class AnonymousConfirmationTestPageTests
{
    [Fact]
    public async Task TestAnonymousConfirmation_CreatesReportAndPreparesMatchingSession()
    {
        var report = new FloodReportSource { Id = Guid.NewGuid(), Reference = "test ref&1", StatusId = Guid.NewGuid() };
        var reports = Substitute.For<IFloodReportSourceRepository>();
        reports.Create(Arg.Any<EligibilityCheckDto>(), Arg.Any<Uri>(), Arg.Any<CancellationToken>())
            .Returns(new Result<FloodReportSource>(true, report, []));
        var data = Substitute.For<ITestService>();
        data.TestData_EligibilityCheckDto.Returns(new EligibilityCheckDto());
        var protectedStorage = new ProtectedSessionStorage(new MemoryJsRuntime(), new EphemeralDataProtectionProvider());
        var session = new SessionStateService(protectedStorage, NullLogger<SessionStateService>.Instance);
        var navigation = new TestNavigationManager();
        var page = new Test(NullLogger<Test>.Instance, protectedStorage, session, data,
            Substitute.For<IGovNotifyEmailSender>(), Substitute.For<IContactRecordRepository>(), reports,
            Substitute.For<IInvestigationRepository>(), Substitute.For<IOutboxMessageService>(),
            Substitute.For<IOptions<GovNotifyOptions>>(), Substitute.For<ISubscribeRecordRepository>(), navigation);

        await session.SaveConfirmationAccessConsumed(true);
        await session.SaveConfirmationLoginPending(true);
        await page.FloodReportSources_TestAnonymousConfirmation();

        Assert.Equal(report.Id, await session.GetFloodReportSourceId());
        Assert.False(await session.GetConfirmationAccessConsumed());
        Assert.False(await session.GetConfirmationLoginPending());
        Assert.True(navigation.ForceLoad);
        var uri = new Uri(navigation.Uri);
        Assert.Equal("/report-flooding/test/signout-confirmation", uri.AbsolutePath);
        Assert.Equal(report.Reference, QueryHelpers.ParseQuery(uri.Query)["reference"].ToString());
        await reports.Received(1).Create(Arg.Any<EligibilityCheckDto>(), Arg.Any<Uri>(), Arg.Any<CancellationToken>());

        var eligibility = Substitute.For<IEligibilityCheckRepository>();
        eligibility.GetByReference(report.Reference, Arg.Any<CancellationToken>())
            .Returns(new EligibilityCheck { FloodReportSource = report });
        var confirmation = new TestConfirmation(eligibility, session, navigation)
        {
            AuthenticationState = Task.FromResult(new AuthenticationState(new System.Security.Claims.ClaimsPrincipal())),
        };
        typeof(Confirmation).GetProperty("Reference", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(confirmation, report.Reference);
        await using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new TestRenderer(services);
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            renderer.Attach(confirmation);
            await confirmation.Initialize();
            await confirmation.AfterFirstRender();
        });

        Assert.True((bool)typeof(Confirmation).GetField("_isSessionOwner", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(confirmation)!);
        Assert.True(await session.GetConfirmationAccessConsumed());
        Assert.Equal(uri.ToString(), navigation.Uri);
        await confirmation.DisposeAsync();
        await page.DisposeAsync();
    }

    [Fact]
    public async Task TestAnonymousConfirmation_DoesNotSignOutWhenCreationFails()
    {
        var reports = Substitute.For<IFloodReportSourceRepository>();
        reports.Create(Arg.Any<EligibilityCheckDto>(), Arg.Any<Uri>(), Arg.Any<CancellationToken>())
            .Returns(new Result<FloodReportSource>(false, null, ["creation failed"]));
        var data = Substitute.For<ITestService>();
        data.TestData_EligibilityCheckDto.Returns(new EligibilityCheckDto());
        var protectedStorage = new ProtectedSessionStorage(new MemoryJsRuntime(), new EphemeralDataProtectionProvider());
        var session = new SessionStateService(protectedStorage, NullLogger<SessionStateService>.Instance);
        var navigation = new TestNavigationManager();
        var page = new Test(NullLogger<Test>.Instance, protectedStorage, session, data,
            Substitute.For<IGovNotifyEmailSender>(), Substitute.For<IContactRecordRepository>(), reports,
            Substitute.For<IInvestigationRepository>(), Substitute.For<IOutboxMessageService>(),
            Substitute.For<IOptions<GovNotifyOptions>>(), Substitute.For<ISubscribeRecordRepository>(), navigation);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(page.FloodReportSources_TestAnonymousConfirmation);

        Assert.Equal("creation failed", error.Message);
        Assert.False(navigation.ForceLoad);
        await page.DisposeAsync();
    }

    private sealed class TestConfirmation(IEligibilityCheckRepository eligibility, SessionStateService session, NavigationManager navigation)
        : Confirmation(NullLogger<Confirmation>.Instance, eligibility, Substitute.For<IMediaItemRepository>(), session, Substitute.For<IAuthorizationService>(), navigation)
    {
        public Task Initialize() => OnInitializedAsync();
        public Task AfterFirstRender() => OnAfterRenderAsync(true);
        protected override void BuildRenderTree(RenderTreeBuilder builder) { }
    }

#pragma warning disable BL0006
    private sealed class TestRenderer(IServiceProvider services) : Renderer(services, NullLoggerFactory.Instance)
    {
        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        public void Attach(IComponent component) => AssignRootComponentId(component);
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
        protected override void HandleException(Exception exception) => throw exception;
    }
#pragma warning restore BL0006

    private sealed class TestNavigationManager : NavigationManager
    {
        public bool ForceLoad { get; private set; }
        public TestNavigationManager() => Initialize("https://example.com/report-flooding/", "https://example.com/report-flooding/test");
        protected override void NavigateToCore(string uri, NavigationOptions options)
        {
            ForceLoad = options.ForceLoad;
            Uri = ToAbsoluteUri(uri).ToString();
        }
    }

    private sealed class MemoryJsRuntime : IJSRuntime
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => InvokeAsync<TValue>(identifier, CancellationToken.None, args);
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            var key = (string)args![0]!;
            if (string.Equals(identifier, "sessionStorage.setItem", StringComparison.Ordinal))
            {
                _values[key] = (string)args[1]!;
                return ValueTask.FromResult(default(TValue)!);
            }
            if (string.Equals(identifier, "sessionStorage.removeItem", StringComparison.Ordinal))
            {
                _values.Remove(key);
                return ValueTask.FromResult(default(TValue)!);
            }
            if (string.Equals(identifier, "sessionStorage.getItem", StringComparison.Ordinal))
            {
                return ValueTask.FromResult((TValue)(object?)_values.GetValueOrDefault(key)!);
            }
            throw new InvalidOperationException($"Unexpected JS call: {identifier}");
        }
    }
}
