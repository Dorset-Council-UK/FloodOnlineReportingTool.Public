using FloodOnlineReportingTool.Contracts.Shared;
using FloodOnlineReportingTool.Database.Models.Contact;
using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;
using FloodOnlineReportingTool.Database.Models.Eligibility;
using FloodOnlineReportingTool.Database.Models.Flood;
using FloodOnlineReportingTool.Database.Models.Investigate;
using FloodOnlineReportingTool.Database.Models.Messaging;
using FloodOnlineReportingTool.Database.Models.Results;
using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Database.Services;
using FloodOnlineReportingTool.GovNotify.Models;
using FloodOnlineReportingTool.GovNotify.Services;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Models;
using FloodOnlineReportingTool.Public.Models.FloodReport.Create;
using FloodOnlineReportingTool.Public.Models.Order;
using FloodOnlineReportingTool.Public.Options;
using FloodOnlineReportingTool.Public.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace FloodOnlineReportingTool.Public.Components.Pages;

[Authorize(Roles = RoleNames.Admin)]
public partial class Test(
    ILogger<Test> logger,
    ProtectedSessionStorage protectedSessionStorage,
    SessionStateService sessionStateService,
    ITestService testService,
    IContactRecordRepository contactRepository,
    IFloodReportSourceRepository floodReportSourceRepository,
    IInvestigationRepository investigationRepository,
    IOutboxMessageService outboxMessageService,
    ISubscribeRecordRepository subscribeRecordRepository,
    IAuthorizationService authorizationService,
    NavigationManager navigationManager,
    IGovNotifyClient govNotifyClient,
    IHostEnvironment environment,
    IOptions<PublicOptions> options
) : IAsyncDisposable
{
    [CascadingParameter]
    public Task<AuthenticationState>? AuthenticationState { get; set; }

    private readonly IReadOnlyCollection<PageInfoWithNote> _floodReportCreatePages = [
        new (FloodReportCreatePages.Home),
        new (FloodReportCreatePages.Location, "(optional <sup>[1]</sup>)"),
        new (FloodReportCreatePages.Address, "(optional <sup>[1]</sup>)"),
        new (FloodReportCreatePages.PropertyType),
        new (FloodReportCreatePages.FloodAreas),
        new (FloodReportCreatePages.TemporaryPostcode, "(optional <sup>[1]</sup>)"),
        new (FloodReportCreatePages.TemporaryAddress, "(optional <sup>[1]</sup>)"),
        new (FloodReportCreatePages.Vulnerability),
        new (FloodReportCreatePages.FloodStarted),
        new (FloodReportCreatePages.FloodDuration, "(optional)"),
        new (FloodReportCreatePages.Cause),
        new (FloodReportCreatePages.SecondaryCause, "(optional)"),
        new (FloodReportCreatePages.Summary),
        new (FloodReportCreatePages.Confirmation),
    ];

    private readonly IReadOnlyCollection<PageInfoWithNote> _investigationPages = [
        new (InvestigationPages.Home),
        new (InvestigationPages.Speed),
        new (InvestigationPages.Destination),
        new (InvestigationPages.Vehicles),
        new (InvestigationPages.InternalHow, "(optional)"),
        new (InvestigationPages.InternalWhen, "(optional)"),
        new (InvestigationPages.PeakDepthsPage),
        new (InvestigationPages.ServiceImpact),
        new (InvestigationPages.CommunityImpact),
        new (InvestigationPages.Blockages),
        new (InvestigationPages.ActionsTaken),
        new (InvestigationPages.HelpReceived),
        new (InvestigationPages.Warnings),
        new (InvestigationPages.WarningSources),
        new (InvestigationPages.Floodline, "(optional)"),
        new (InvestigationPages.History),
        new (InvestigationPages.Summary),
        new (InvestigationPages.Confirmation),
    ];

    private readonly CancellationTokenSource _cts = new();

    // Protected storage
    private record ProtectedStorageInfo(string Label)
    {
        internal bool Exists { get; set; }
    };
    private readonly Dictionary<string, ProtectedStorageInfo> _protectedStorageInfos = new(StringComparer.Ordinal)
    {
        { SessionConstants.FloodReportSourceId, new ProtectedStorageInfo("Flood report source ID") },
        { SessionConstants.EligibilityCheck, new ProtectedStorageInfo("Eligibility check") },
        { SessionConstants.EligibilityCheck_ExtraData, new ProtectedStorageInfo("Eligibility check extra data") },
        { SessionConstants.Investigation, new ProtectedStorageInfo("Investigation") },
        { SessionConstants.VerificationId, new ProtectedStorageInfo("Verification ID") },
    };

    private string _userId = string.Empty;
    private bool _hasAdminAccess;

    // Flood report sources
    private int _floodReportSourcesCount;
    private int _floodReportSourcesCountUser;
    private string? _floodReportSourcesConfirmationReference;
    private Guid _floodReportSourcesConfirmationId;

    // Contact records
    private int _contactRecordsCount;
    private int _contactRecordsCountUser;

    // Subscribe records
    private int _subscribeRecordsCount;
    private int _subscribeRecordsCountUser;

    // Investigation
    private int _investigationsCount;
    private FloodReportSource? _investigationFloodReportSource;

    // Outbox messages
    private int _outboxMessageCount;
    private int _outboxMessageCountPending;
    private int _outboxMessageCountProcessed;
    private int _outboxMessageCountFailed;

    // Notifications
    private string _requestMoreReference = string.Empty;
    private string? _requestMoreMessage;
    private bool _requestMoreFailed;
    private bool _requestMoreInProgress;

    private string SignInUrl
    {
        get
        {
            var redirectUri = navigationManager.SignInRedirectUri;
            return string.IsNullOrWhiteSpace(redirectUri) ? AccountPages.SignIn.Url : $"{AccountPages.SignIn.Url}?redirectUri={redirectUri}";
        }
    }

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
        if (AuthenticationState is not null)
        {
            var authState = await AuthenticationState;
            if (!(await authorizationService.AuthorizeAsync(authState.User, PolicyNames.Admin)).Succeeded)
            {
                return;
            }

            _hasAdminAccess = true;
            _userId = authState.User.UserId ?? "";
            if (string.IsNullOrWhiteSpace(_userId))
            {
                logger.LogError("The authenticated user does not have a valid OID / Object ID claim.");
                throw new InvalidOperationException("User must have a valid OID / Object ID claim to access the test page.");
            }

            // Protected storage
            await ProtectedStorage_Refresh();

            // Flood report sources
            await FloodReportSourcesCounts_Refresh();

            // Contact records
            await ContactRecords_Refresh();

            // Subscribe records
            await SubscribeRecords_Refresh();
            
            // Investigation
            await InvestigationsCount_Refresh();

            // Outbox messages
            await OutboxMessage_GetCounts();
        }
    }

    private async Task SubscribeRecords_Refresh()
    {
        _subscribeRecordsCount = await subscribeRecordRepository.Count(_cts.Token);
        _subscribeRecordsCountUser = await subscribeRecordRepository.Count(_userId, _cts.Token);
    }

    private async Task ContactRecords_Refresh()
    {
        _contactRecordsCount = await contactRepository.Count(_cts.Token);
        _contactRecordsCountUser = await contactRepository.Count(_userId, _cts.Token);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && _hasAdminAccess)
        {
            // Notifications
            await TestRedaction();

            StateHasChanged();
        }
    }

    private async Task Notifcation_SendTest()
    {
        string? emailAddress = null;
        if (AuthenticationState is not null)
        {
            var authState = await AuthenticationState;
            if (authState.User.Identity?.IsAuthenticated is true)
            {
                emailAddress = authState.User.Email;
            }
        }

        if (string.IsNullOrWhiteSpace(emailAddress))
        {
            logger.LogWarning("Cannot send test notification because the authenticated user does not have a valid email address.");
            throw new InvalidOperationException("Cannot send test notification because the authenticated user does not have a valid email address.");
        }

        TestNotification notification = new()
        {
            EmailAddress = emailAddress,
            FromDevelopment = environment.IsDevelopment(),
            TestMessage = "This is a test of the FORT notification system - public reporting project.",
        };
        await govNotifyClient.SendTestNotification(notification);
    }

    private async Task Notifcation_RequestMoreSendTest()
    {
        if (_requestMoreInProgress)
        {
            return;
        }

        _requestMoreMessage = null;
        _requestMoreFailed = false;
        if (string.IsNullOrWhiteSpace(_requestMoreReference))
        {
            _requestMoreFailed = true;
            _requestMoreMessage = "Enter a flood report reference.";
            return;
        }

        _requestMoreInProgress = true;
        try
        {
            Uri investigationUrl = new(new Uri(navigationManager.BaseUri), $"{InvestigationPages.Home.Url}/{_requestMoreReference.Trim()}");
            var result = await floodReportSourceRepository.Update(
                _requestMoreReference.Trim(), RecordStatusIds.ActionNeeded, investigationUrl, ct: _cts.Token);
            _requestMoreFailed = !result.IsSuccess;
            _requestMoreMessage = result.IsSuccess
                ? "The status was updated and the notification was sent."
                : string.Join(" ", result.Errors);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to update the report or send the investigation request.");
            _requestMoreFailed = true;
            _requestMoreMessage = "The request failed. The status may have been updated before the notification failed; check the report and logs before retrying.";
        }
        finally
        {
            _requestMoreInProgress = false;
        }
    }

    private async Task TestRedaction()
    {
        // Test with fake data - should return consistent output
        SubscribeRecord testSubscriber = new()
        {
            Id = Guid.NewGuid(),
            IsRecordOwner = true,
            ContactType = ContactRecordType.Tenant,
            ContactName = "Test User",
            EmailAddress = "test@email.com",
            PhoneNumber = "01234567890",
            IsEmailVerified = true,
            IsSubscribed = true,
            CreatedUtc = DateTimeOffset.UtcNow,
            RedactionDate = DateTimeOffset.UtcNow.AddYears(1),
        };

        ContactRecord testContact = new()
        {
            Id = Guid.NewGuid(),
            CreatedUtc = DateTimeOffset.UtcNow,
            RedactionDate = DateTimeOffset.UtcNow.AddYears(1),
            SubscribeRecords = [testSubscriber],
        };

        logger.LogSubscriberRecord(testSubscriber);
        logger.LogInformation("Contact Record {owner}", testContact);

        // Trigger the redaction on real data
        var testId = await testService.GetRandomFloodReportSourceWithSubscriber(_cts.Token);
        if (testId.HasValue)
        {
            var subscribeRecord = await subscribeRecordRepository.GetReportOwnerContactByReport(testId.Value, _cts.Token);
            if (subscribeRecord is not null)
            {
                logger.LogDebug("Testing redaction on subscription record ID: {SubscriptionID}", subscribeRecord.Id);
            }
        }
    }

    // Protected storage
    private async Task ProtectedStorage_Refresh()
    {
        foreach (var info in _protectedStorageInfos)
        {
            if (info.Key is SessionConstants.FloodReportSourceId)
            {
                var result = await protectedSessionStorage.GetAsync<Guid?>(info.Key);
                info.Value.Exists = result.Success && result.Value is not null && result.Value != Guid.Empty;
            }
            else if (info.Key is SessionConstants.EligibilityCheck)
            {
                var result = await protectedSessionStorage.GetAsync<EligibilityCheckDto?>(info.Key);
                info.Value.Exists = result.Success && result.Value is not null;
            }
            else if (info.Key is SessionConstants.EligibilityCheck_ExtraData)
            {
                var result = await protectedSessionStorage.GetAsync<ExtraData?>(info.Key);
                info.Value.Exists = result.Success && result.Value is not null;
            }
            else if (info.Key is SessionConstants.Investigation)
            {
                var result = await protectedSessionStorage.GetAsync<InvestigationDto?>(info.Key);
                info.Value.Exists = result.Success && result.Value is not null;
            }
            else if (info.Key is SessionConstants.VerificationId)
            {
                var result = await protectedSessionStorage.GetAsync<Guid?>(info.Key);
                info.Value.Exists = result.Success && result.Value is not null && result.Value != Guid.Empty;
            }
            else
            {
                throw new InvalidOperationException($"Cannot refresh protected storage information for key {info.Key}");
            }
        }
    }
    private async Task ProtectedStorage_Delete(string key)
    {
        await protectedSessionStorage.DeleteAsync(key);
        await ProtectedStorage_Refresh();
    }
    private async Task ProtectedStorage_Delete(string[] keys)
    {
        foreach (var key in keys)
        {
            await protectedSessionStorage.DeleteAsync(key);
        }
        await ProtectedStorage_Refresh();
    }
    private async Task ProtectedStorage_Create(string key)
    {
        if (key is SessionConstants.FloodReportSourceId)
        {
            await protectedSessionStorage.SetAsync(key, Guid.NewGuid());
        }
        else if (key is SessionConstants.EligibilityCheck)
        {
            await protectedSessionStorage.SetAsync(key, testService.TestData_EligibilityCheckDto);
        }
        else if (key is SessionConstants.EligibilityCheck_ExtraData)
        {
            await protectedSessionStorage.SetAsync(key, testService.TestData_EligibilityCheck_ExtraData);
        }
        else if (key is SessionConstants.Investigation)
        {
            await protectedSessionStorage.SetAsync(key, testService.TestData_InvestigationDto);
        }
        else if (key is SessionConstants.VerificationId)
        {
            await protectedSessionStorage.SetAsync(key, Guid.NewGuid());
        }
        else
        {
            throw new InvalidOperationException($"Cannot create protected storage information for key {key}");
        }

        await ProtectedStorage_Refresh();
    }
    private async Task ProtectedStorage_Create(string[] keys)
    {
        foreach (var key in keys)
        {
            await ProtectedStorage_Create(key);
        }
    }

    // Flood report sources
    private async Task FloodReportSourcesCounts_Refresh()
    {
        _floodReportSourcesCount = await floodReportSourceRepository.Count(_cts.Token);
        _floodReportSourcesCountUser = await floodReportSourceRepository.Count(_userId, _cts.Token);
    }
    private async Task FloodReportSources_CreateTestConfirmation()
    {
        var viewUriBase = navigationManager.ToAbsoluteUri($"{FloodReportPages.Details.Url}/");
        var createResult = await floodReportSourceRepository.Create(testService.TestData_EligibilityCheckDto, viewUriBase, options.Value.Customer, _cts.Token);
        if (!createResult.IsSuccess)
        {
            logger.LogError("Failed to create a test flood report source.");
            throw new InvalidOperationException(string.Join(", ", createResult.Errors));
        }

        await ProtectedStorage_Delete([
            SessionConstants.EligibilityCheck,
            SessionConstants.EligibilityCheck_ExtraData,
            SessionConstants.FloodReportSourceId,
        ]);
        await FloodReportSourcesCounts_Refresh();
        _floodReportSourcesConfirmationReference = createResult.Value.Reference;
        _floodReportSourcesConfirmationId = createResult.Value.Id;
    }

    internal async Task FloodReportSources_TestAnonymousConfirmation()
    {
        if (_floodReportSourcesConfirmationReference is null)
        {
            await FloodReportSources_CreateTestConfirmation();
        }

        if (_floodReportSourcesConfirmationId == Guid.Empty || string.IsNullOrWhiteSpace(_floodReportSourcesConfirmationReference))
        {
            logger.LogError("The test confirmation report is missing its ID or reference.");
            throw new InvalidOperationException("The test confirmation report is missing its ID or reference.");
        }

        await sessionStateService.SaveFloodReportSourceId(_floodReportSourcesConfirmationId);
        await sessionStateService.SaveConfirmationAccessConsumed(consumed: false);
        await sessionStateService.SaveConfirmationLoginPending(pending: false);

        var parameters = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["reference"] = _floodReportSourcesConfirmationReference,
        };
        var url = navigationManager.GetUriWithQueryParameters("test/signout-confirmation", parameters.AsReadOnly());
        navigationManager.NavigateTo(url, forceLoad: true);
    }

    // Investigation
    private async Task InvestigationsCount_Refresh()
    {
        _investigationsCount = await investigationRepository.Count(_cts.Token);
    }
    private async Task Investigation_AddTestFloodReportSource()
    {
        // flood report source
        var viewUriBase = navigationManager.ToAbsoluteUri($"{FloodReportPages.Details.Url}/");
        var createReportResult = await floodReportSourceRepository.Create(testService.TestData_EligibilityCheckDto, viewUriBase, options.Value.Customer, _cts.Token);
        if (!createReportResult.IsSuccess)
        {
            logger.LogError("Failed to create a test flood report source for investigation.");
            throw new InvalidOperationException(string.Join(", ", createReportResult.Errors));
        }
        var floodReportSourceId = createReportResult.Value.Id;
        await testService.TestFloodReportSource_SetInvestigationHasStarted(floodReportSourceId, _cts.Token);
        await FloodReportSourcesCounts_Refresh();

        // contact record
        var result = await contactRepository.Create(_userId, floodReportSourceId, _cts.Token);
        (Guid? id, string? error) createContactRecordOutcome = result switch
        {
            ContactRecord contact => (contact.Id, null),
            ContactRecordAlreadyExists => (null, "Cannot create contact record for user, a record already exists."),
            FloodReportSourceNotFound => (null, "Cannot create contact record, no flood report found."),
            FloodReportSourceInvalidId => (null, "Cannot create contact record with empty flood report ID."),
        };
        if (createContactRecordOutcome.error is not null)
        {
            logger.LogError("Failed to create a test contact record for investigation: {ErrorMessage}", createContactRecordOutcome.error);
            throw new InvalidOperationException(createContactRecordOutcome.error);
        }

        if (createContactRecordOutcome.id is null)
        {
            logger.LogError("Couldn't create a contact record.");
            throw new InvalidOperationException("Couldn't create a contact record.");
        }
        Guid contactRecordId = createContactRecordOutcome.id.Value;

        // subscribe record
        var subscribeRecordDto = testService.TestData_SubscribeRecordDto with
        {
            ContactType = ContactRecordType.HomeOwner,
            IsRecordOwner = true,
        };
        var createSubscribeResult = await subscribeRecordRepository.Create(contactRecordId, subscribeRecordDto, subscribeRecordDto.EmailAddress, userPresent: true, _cts.Token);
        if (!createSubscribeResult.IsSuccess)
        {
            logger.LogError("Failed to create a test subscribe record for investigation.");
            throw new InvalidOperationException(string.Join(", ", createSubscribeResult.Errors));
        }

        // investigation
        var investigationDto = testService.TestData_InvestigationDto with
        {
            FloodReportSourceId = floodReportSourceId,
        };
        var createInvestigationResult = await investigationRepository.CreateForFloodReportSource(_userId, investigationDto, _cts.Token);
        if (!createInvestigationResult.IsSuccess)
        {
            logger.LogError("Failed to create a test investigation.");
            throw new InvalidOperationException(string.Join(", ", createInvestigationResult.Errors));
        }

        await ProtectedStorage_Delete(SessionConstants.Investigation);
        await InvestigationsCount_Refresh();

        // get the final updated flood report source, status, and investigation
        _investigationFloodReportSource = await floodReportSourceRepository.GetById(floodReportSourceId, _cts.Token);
    }

    // Outbox messages
    private async Task OutboxMessage_GetCounts()
    {
        _outboxMessageCount = await outboxMessageService.Count(_cts.Token);
        _outboxMessageCountPending = await outboxMessageService.Count(MessageStatus.Pending, _cts.Token);
        _outboxMessageCountProcessed = await outboxMessageService.Count(MessageStatus.Processed, _cts.Token);
        _outboxMessageCountFailed = await outboxMessageService.Count(MessageStatus.Failed, _cts.Token);
    }
    private async Task OutboxMessage_FloodReportSourceCreated_Add(MessageStatus messageStatus)
    {
        _ = await testService.TestOutboxMessage_FloodReportSourceCreated(messageStatus, options.Value.Customer, _cts.Token)
            ?? throw new Exception("Failed to create a test outbox message.");
        await OutboxMessage_GetCounts();
    }
    private async Task OutboxMessage_FloodReportSourceUpdated_Add(MessageStatus messageStatus)
    {
        _ = await testService.TestOutboxMessage_FloodReportSourceUpdated(messageStatus, options.Value.Customer, _cts.Token)
            ?? throw new Exception("Failed to create a test outbox message.");
        await OutboxMessage_GetCounts();
    }
}
