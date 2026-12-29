using Azure.Messaging.ServiceBus;
using FloodOnlineReportingTool.Contracts;
using FloodOnlineReportingTool.Contracts.Topics;
using FloodOnlineReportingTool.Database.Repositories;
using Messaging.Options;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Messaging.Consumers;

public sealed class FloodReportSourceVerifyContactConsumer(
    ILogger<FloodReportSourceVerifyContactConsumer> logger,
    IServiceScopeFactory scopeFactory,
    IOptions<MessagingOptions> messagingOptions,
    IOptions<PublicOptions> riskManagementOptions
) : IInboxConsumer
{
    private readonly MessagingOptions _options = messagingOptions.Value;
    private readonly PublicOptions _riskOptions = riskManagementOptions.Value;

    public string ContractName => nameof(FloodReportSourceVerifyContact);

    public string TopicName => $"{TopicNames.FloodReportSourceVerifyContact}{_options.TopicSuffix}";

    public ServiceBusProcessorOptions ProcessorOptions => new()
    {
        AutoCompleteMessages = false,
        MaxConcurrentCalls = 2,
    };

    private readonly JsonSerializerOptions _jsonOptions = JsonSerializerOptions.Web;

    public async Task HandleMessage(ProcessMessageEventArgs args)
    {
        logger.LogInformation("Consuming contract: {Contract}", ContractName);

        try
        {
            var message = JsonSerializer.Deserialize<FloodReportSourceVerifyContact>(args.Message.Body, _jsonOptions);
            if (message is null)
            {
                logger.LogError("Reading {Contract} {MessageId} failed", ContractName, args.Message.MessageId);
                await args.DeadLetterMessageAsync(args.Message, "Message could not be read", cancellationToken: args.CancellationToken);
                return;
            }

            if (!message.Customer.HasFlag(_riskOptions.Customer))
            {
                logger.LogError("Ignoring {Contract} {MessageId} - other customer", ContractName, args.Message.MessageId);
                await args.CompleteMessageAsync(args.Message, args.CancellationToken);
                return;
            }

            // InboxWorker and Consumers are singletons, so we have to create a scope to our service
            await using var scope = scopeFactory.CreateAsyncScope();
            ISubscribeRecordRepository subscribeRecordRepository = scope.ServiceProvider.GetRequiredService<ISubscribeRecordRepository>();
            var result = await subscribeRecordRepository.UpdateVerificationStatus(message.SubscribeRecordId, false, args.CancellationToken);

            if (!result.IsSuccess)
            {
                logger.LogError("Updating {Contract} {MessageId} failed: {Errors}", ContractName, args.Message.MessageId, string.Join(", ", result.Errors));
                await args.DeadLetterMessageAsync(args.Message, "Update failed", string.Join(", ", result.Errors), args.CancellationToken);
                return;
            }

            await args.CompleteMessageAsync(args.Message, args.CancellationToken);
            logger.LogInformation("Processed {Contract} {MessageId}", ContractName, args.Message.MessageId);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Message could not be deserialized for {Contract} {MessageId}", ContractName, args.Message.MessageId);
            await args.DeadLetterMessageAsync(args.Message, "JSON exception", ex.Message, args.CancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing {Contract} {MessageId}", ContractName, args.Message.MessageId);
            await args.DeadLetterMessageAsync(args.Message, "Unexpected exception", ex.Message, args.CancellationToken);
        }
    }

    public Task HandleError(ProcessErrorEventArgs args)
    {
        logger.LogCritical(args.Exception, "{Contract} error on Entity path: {EntityPath} Source: {ErrorSource}", ContractName, args.EntityPath, args.ErrorSource);
        return Task.CompletedTask;
    }
}