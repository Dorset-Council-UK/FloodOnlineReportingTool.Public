using FloodOnlineReportingTool.Database.DbContexts;
using FloodOnlineReportingTool.Database.Models.Messaging;
using FloodOnlineReportingTool.GovNotify.Models;
using FloodOnlineReportingTool.GovNotify.Services;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Text.Json;

namespace Messaging;

public sealed class NotifyWorker(
    ILogger<NotifyWorker> logger,
    IServiceProvider serviceProvider
) : BackgroundService
{
    public const string ActivitySourceName = "NotifyWorker";
    private static readonly ActivitySource _activitySource = new(ActivitySourceName);
    private const int BatchSize = 10;
    private readonly JsonSerializerOptions _jsonOptions = JsonSerializerOptions.Web;

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Notify worker has started...");

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));

        while (await timer.WaitForNextTickAsync(cancellationToken))
        {
            using var activity = _activitySource.StartActivity("Processing notification messages", ActivityKind.Producer);
            logger.LogDebug("Checking for pending notification messages");

            try
            {
                await ProcessBatchAsync(activity, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // Cancellation requested — exit gracefully
                break;
            }
            catch (Exception ex)
            {
                activity?.AddException(ex);
                logger.LogError(ex, "Error processing notification messages");
            }
        }

        logger.LogInformation("Notification worker stopping...");
    }

    private async Task ProcessBatchAsync(Activity? activity, CancellationToken cancellationToken)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var publicDbContext = scope.ServiceProvider.GetRequiredService<PublicDbContext>();
        List<GovNotifyMessage> pendingMessages = await publicDbContext.GovNotifyMessages
            .Where(m => m.Status == MessageStatus.Pending)
            .OrderByDescending(m => m.Priority)
            .ThenBy(m => m.Created) // FIFO processing
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        if (pendingMessages.Count == 0)
        {
            logger.LogDebug("No pending notification messages");
            return;
        }

        logger.LogInformation("Processing {MessageCount} notification message(s)", pendingMessages.Count);

        foreach (var notificationMessage in pendingMessages)
        {
            await ProcessNotificationAsync(notificationMessage, scope.ServiceProvider, activity);
        }

        await publicDbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task ProcessNotificationAsync(GovNotifyMessage notificationMessage, IServiceProvider scopedServices, Activity? activity)
    {
        try
        {
            string templateName = GetTemplateName(notificationMessage.MessageType);
            var govNotifyClient = scopedServices.GetRequiredService<IGovNotifyClient>();

            switch (templateName)
            {
                case nameof(ReportSubmittedNotification):
                    await SendReportSubmittedNotification(notificationMessage, govNotifyClient);
                    break;
                case nameof(ReportSubmittedCopyNotification):
                    await SendReportSubmittedCopyNotification(notificationMessage, govNotifyClient);
                    break;
                case nameof(InvestigationRequestNotification):
                    await SendInvestigationRequestNotification(notificationMessage, govNotifyClient);
                    break;
                case nameof(EmailVerificationNotification):
                    await SendEmailVerificationNotification(notificationMessage, govNotifyClient);
                    break;
                case nameof(EmailVerificationLinkNotification):
                    await SendEmailVerificationLinkNotification(notificationMessage, govNotifyClient);
                    break;
                case nameof(ContactDeletedNotification):
                    await SendContactDeletedNotification(notificationMessage, govNotifyClient);
                    break;
                case nameof(TestNotification):
                    await SendTestNotification(notificationMessage, govNotifyClient);
                    break;
                default:
                    throw new NotSupportedException($"Notification type {notificationMessage.MessageType} is not supported.");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            notificationMessage.Status = MessageStatus.Failed;
            notificationMessage.ErrorReason = ex.Message;

            activity?.AddException(ex);
            logger.LogError(ex, "Failed to send notification message {MessageId}", notificationMessage.Id);
        }
    }

    private string GetTemplateName(string messageType)
    {
        var templateName = messageType switch
        {
            nameof(ReportSubmittedNotification) => "ReportSubmittedNotification",
            nameof(ReportSubmittedCopyNotification) => "ReportSubmittedCopyNotification",
            nameof(InvestigationRequestNotification) => "InvestigationRequestNotification",
            nameof(EmailVerificationNotification) => "EmailVerificationNotification",
            nameof(EmailVerificationLinkNotification) => "EmailVerificationLinkNotification",
            nameof(ContactDeletedNotification) => "ContactDeletedNotification",
            nameof(TestNotification) => "TestNotification",
            _ => throw new NotSupportedException($"Notification type {messageType} is not supported."),
        };

        return templateName;
    }

    private async Task SendReportSubmittedNotification(
    GovNotifyMessage notificationMessage,
    IGovNotifyClient govNotifyClient)
    {
        var message = JsonSerializer.Deserialize<ReportSubmittedNotification>(
            notificationMessage.Message,
            _jsonOptions)
            ?? throw new InvalidOperationException("Unable to process this notification.");

        await govNotifyClient.SendReportSubmittedNotification(message);

        notificationMessage.Status = MessageStatus.Processed;
        notificationMessage.Delivered = DateTimeOffset.UtcNow;

        logger.LogInformation(
            "Sent notification message {MessageId} for new flood report",
            notificationMessage.Id);
    }

    private async Task SendReportSubmittedCopyNotification(
    GovNotifyMessage notificationMessage,
    IGovNotifyClient govNotifyClient)
    {
        var message = JsonSerializer.Deserialize<ReportSubmittedCopyNotification>(
            notificationMessage.Message,
            _jsonOptions)
            ?? throw new InvalidOperationException("Unable to process this notification.");

        await govNotifyClient.SendReportSubmittedCopyNotification(message);

        notificationMessage.Status = MessageStatus.Processed;
        notificationMessage.Delivered = DateTimeOffset.UtcNow;

        logger.LogInformation(
            "Sent carbon copy notification message {MessageId} for new flood report",
            notificationMessage.Id);
    }

    private async Task SendInvestigationRequestNotification(
    GovNotifyMessage notificationMessage,
    IGovNotifyClient govNotifyClient)
    {
        var message = JsonSerializer.Deserialize<InvestigationRequestNotification>(
            notificationMessage.Message,
            _jsonOptions)
            ?? throw new InvalidOperationException("Unable to process this notification.");

        await govNotifyClient.SendInvestigationRequestNotification(message);

        notificationMessage.Status = MessageStatus.Processed;
        notificationMessage.Delivered = DateTimeOffset.UtcNow;

        logger.LogInformation(
            "Sent investigation request notification message {MessageId} for flood report",
            notificationMessage.Id);
    }

    private async Task SendEmailVerificationNotification(
    GovNotifyMessage notificationMessage,
    IGovNotifyClient govNotifyClient)
    {
        var message = JsonSerializer.Deserialize<EmailVerificationNotification>(
            notificationMessage.Message,
            _jsonOptions)
            ?? throw new InvalidOperationException("Unable to process this notification.");

        await govNotifyClient.SendEmailVerificationNotification(message);

        notificationMessage.Status = MessageStatus.Processed;
        notificationMessage.Delivered = DateTimeOffset.UtcNow;

        logger.LogInformation(
            "Sent email verification notification message {MessageId} for additional contact",
            notificationMessage.Id);
    }

    private async Task SendEmailVerificationLinkNotification(
    GovNotifyMessage notificationMessage,
    IGovNotifyClient govNotifyClient)
    {
        var message = JsonSerializer.Deserialize<EmailVerificationLinkNotification>(
            notificationMessage.Message,
            _jsonOptions)
            ?? throw new InvalidOperationException("Unable to process this notification.");

        await govNotifyClient.SendEmailVerificationLinkNotification(message);

        notificationMessage.Status = MessageStatus.Processed;
        notificationMessage.Delivered = DateTimeOffset.UtcNow;

        logger.LogInformation(
            "Sent email verification link notification message {MessageId} for additional contact",
            notificationMessage.Id);
    }

    private async Task SendContactDeletedNotification(
    GovNotifyMessage notificationMessage,
    IGovNotifyClient govNotifyClient)
    {
        var message = JsonSerializer.Deserialize<ContactDeletedNotification>(
            notificationMessage.Message,
            _jsonOptions)
            ?? throw new InvalidOperationException("Unable to process this notification.");

        await govNotifyClient.SendContactDeletedNotification(message);

        notificationMessage.Status = MessageStatus.Processed;
        notificationMessage.Delivered = DateTimeOffset.UtcNow;

        logger.LogInformation(
            "Sent contact deleted notification message {MessageId} for additional contact",
            notificationMessage.Id);
    }

    private async Task SendTestNotification(
    GovNotifyMessage notificationMessage,
    IGovNotifyClient govNotifyClient)
    {
        var message = JsonSerializer.Deserialize<TestNotification>(
            notificationMessage.Message,
            _jsonOptions)
            ?? throw new InvalidOperationException("Unable to process this notification.");

        await govNotifyClient.SendTestNotification(message);

        notificationMessage.Status = MessageStatus.Processed;
        notificationMessage.Delivered = DateTimeOffset.UtcNow;

        logger.LogInformation(
            "Sent test notification message {MessageId}",
            notificationMessage.Id);
    }
}
