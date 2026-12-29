using FloodOnlineReportingTool.Contracts;
using FloodOnlineReportingTool.Contracts.Shared;
using FloodOnlineReportingTool.Database.DbContexts;
using FloodOnlineReportingTool.Database.Models.Eligibility;
using FloodOnlineReportingTool.Database.Models.Flood;
using FloodOnlineReportingTool.Database.Models.Messaging;
using FloodOnlineReportingTool.Database.Models.ResultModels;
using FloodOnlineReportingTool.Database.Options;
using FloodOnlineReportingTool.GovNotify.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text.Json;

namespace FloodOnlineReportingTool.Database.Repositories;

public class FloodReportSourceRepository(
    ILogger<FloodReportSourceRepository> logger,
    ICommonRepository commonRepository,
    IOptions<GISOptions> options,
    IDbContextFactory<PublicDbContext> contextFactory,
    IHostEnvironment environment
) : IFloodReportSourceRepository
{
    private readonly GISOptions _gisOptions = options.Value;
    private readonly JsonSerializerOptions _jsonOptions = JsonSerializerOptions.Web;

    public async Task<int> Count(CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.FloodReportSources.CountAsync(cancellationToken);
    }

    public async Task<int> Count(string userId, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.FloodReportSources
            .Where(frs => frs.ContactRecords.Any(cr => cr.ContactUserId == userId))
            .CountAsync(cancellationToken);
    }

    public async Task<bool> ReportOwnedByUser(string userId, string reference, CancellationToken ct)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);

        return await OwnedByUser(context.FloodReportSources, userId, reference).AnyAsync(ct);
    }

    private static IQueryable<FloodReportSource> OwnedByUser(IQueryable<FloodReportSource> reports, string userId, string reference) =>
        reports.Where(report => report.Reference == reference && report.ContactRecords.Any(contact =>
            contact.ContactUserId == userId && contact.SubscribeRecords.Any(subscription => subscription.IsRecordOwner)));

    public async Task<IReadOnlyCollection<FloodReportSource>> ReportedByUser(string userId, CancellationToken ct)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);

        // EligibilityCheck and Investigation auto include
        return await context.ContactRecords
            .AsNoTracking()
            .AsSplitQuery()
            .Where(cr => cr.ContactUserId == userId)
            .SelectMany(cr => cr.FloodReportSources)
            .Include(frs => frs.ContactRecords)
            .Include(frs => frs.EligibilityCheck)
            .Include(frs => frs.Investigation)
            .Include(frs => frs.Status)
            .OrderByDescending(frs => frs.CreatedUtc)
            .ToListAsync(ct);
    }

    public async Task<FloodReportSource?> GetOwnedByUser(string userId, string reference, CancellationToken ct)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);

        return await OwnedByUser(context.FloodReportSources, userId, reference)
            .AsNoTracking()
            .AsSplitQuery()
            .Include(frs => frs.ContactRecords)
            .Include(frs => frs.EligibilityCheck)
            .Include(frs => frs.Investigation)
            .Include(frs => frs.Status)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<FloodReportSource?> ReportedByUser(string userId, string reference, CancellationToken ct)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);

        // EligibilityCheck and Investigation auto include
        return await context.ContactRecords
            .AsNoTracking()
            .AsSplitQuery()
            .Where(cr => cr.ContactUserId == userId)
            .SelectMany(cr => cr.FloodReportSources)
            .Where(frs => frs.Reference == reference)
            .Include(frs => frs.ContactRecords)
            .Include(frs => frs.EligibilityCheck)
            .Include(frs => frs.Investigation)
            .Include(frs => frs.Status)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<Result<FloodReportSource>> EnableContactSubscriptionsForReport(Guid floodReportSourceId, CancellationToken ct)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);

        await context.ContactSubscribeRecords
            .Where(subscription => subscription.ContactRecord != null &&
                subscription.ContactRecord.FloodReportSources.Any(report => report.Id == floodReportSourceId) &&
                (subscription.IsRecordOwner || subscription.IsEmailVerified) && !subscription.IsSubscribed)
            .ExecuteUpdateAsync(setters => setters.SetProperty(subscription => subscription.IsSubscribed, true), ct);

        var floodReportSource = await context.FloodReportSources
            .AsNoTracking()
            .Include(frs => frs.ContactRecords)
                .ThenInclude(cr => cr.SubscribeRecords)
            .Include(frs => frs.EligibilityCheck)
            .FirstOrDefaultAsync(frs => frs.Id == floodReportSourceId, ct);

        if (floodReportSource is null)
        {
            logger.LogInformation("Flood report source with ID {FloodReportSourceId} not found", floodReportSourceId);
            return Result<FloodReportSource>.Failure(["Flood report not found."]);
        }

        return Result<FloodReportSource>.Success(floodReportSource);
    }

    public async Task<Result<FloodReportSource>> EnableOwnContactSubscriptionForReport(Guid floodReportSourceId, string userId, CancellationToken ct)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);
        var report = await context.FloodReportSources
            .Include(frs => frs.ContactRecords)
                .ThenInclude(contact => contact.SubscribeRecords)
            .Include(frs => frs.EligibilityCheck)
            .FirstOrDefaultAsync(frs => frs.Id == floodReportSourceId, ct);

        var owner = report?.ContactRecords
            .Where(contact => contact.ContactUserId == userId)
            .SelectMany(contact => contact.SubscribeRecords)
            .FirstOrDefault(subscription => subscription.IsRecordOwner);
        if (owner is null)
        {
            logger.LogWarning("Owner subscription not found for flood report source {FloodReportSourceId}", floodReportSourceId);
            return Result<FloodReportSource>.Failure(["Your subscription could not be found."]);
        }

        owner.IsSubscribed = true;
        await context.SaveChangesAsync(ct);
        return Result<FloodReportSource>.Success(report!);
    }

    private async Task<string> CreateReference(CancellationToken ct)
    {
        var reference = GenerateReferenceId();
        //check existence of reference
        var reportWithReferenceExists = await ReportWithReferenceExists(reference, ct);
        var iteration = 0;
        var maxIterations = 100;
        while (reportWithReferenceExists && iteration < maxIterations)
        {
            reference = GenerateReferenceId();
            reportWithReferenceExists = await ReportWithReferenceExists(reference, ct);
            iteration++;
        }
        if(!reportWithReferenceExists)
        {
            logger.LogInformation("Creating a new flood report source reference number {Reference}.", reference);
            return reference;
        }

        logger.LogError("Could not generate a unique reference after {maxIterations} tries", maxIterations);
        throw new Exception("Could not generate a unique reference");
    }

    public async Task<IReadOnlyCollection<FloodReportSource>> GetAllOverview(CancellationToken ct)
    {
        logger.LogInformation("Getting all flood report sources, with simple overview information.");

        await using var context = await contextFactory.CreateDbContextAsync(ct);

        return await context.FloodReportSources
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Include(frs => frs.Status)
            .Include(frs => frs.EligibilityCheck)
            .OrderByDescending(frs => frs.CreatedUtc)
            .ToListAsync(ct);
    }

    public async Task<FloodReportSource?> GetById(Guid floodReportSourceId, CancellationToken ct)
    {
        logger.LogInformation("Getting flood report source by ID: {FloodReportSourceId}.", floodReportSourceId);

        await using var context = await contextFactory.CreateDbContextAsync(ct);

        // Include all related tables
        return await context.FloodReportSources
            .AsNoTracking()
            .AsSplitQuery()
            .Include(frs => frs.EligibilityCheck)
                .ThenInclude(ec => ec.Residentials)
            .Include(frs => frs.EligibilityCheck)
                .ThenInclude(ec => ec.Commercials)
            .Include(frs => frs.EligibilityCheck)
                .ThenInclude(ec => ec.Causes)
            .Include(frs => frs.EligibilityCheck)
                .ThenInclude(ec => ec.SecondaryCauses)
            .Include(frs => frs.Investigation)
            .Include(frs => frs.ContactRecords)
            .Include(frs => frs.Status)
            .FirstOrDefaultAsync(frs => frs.Id == floodReportSourceId, ct);
    }

    public async Task<FloodReportSource?> GetByReference(string reference, CancellationToken ct)
    {
        logger.LogInformation("Getting flood report source by reference number {Reference}.", reference);

        await using var context = await contextFactory.CreateDbContextAsync(ct);

        // Include all related tables
        return await context.FloodReportSources
            .AsNoTracking()
            .AsSplitQuery()
            .Include(frs => frs.EligibilityCheck)
                .ThenInclude(ec => ec.Residentials)
            .Include(frs => frs.EligibilityCheck)
                .ThenInclude(ec => ec.Commercials)
            .Include(frs => frs.EligibilityCheck)
                .ThenInclude(ec => ec.Causes)
            .Include(frs => frs.EligibilityCheck)
                .ThenInclude(ec => ec.SecondaryCauses)
            .Include(frs => frs.Investigation)
            .Include(frs => frs.ContactRecords)
            .Include(frs => frs.Status)
            .FirstOrDefaultAsync(frs => frs.Reference == reference, ct);
    }

    public async Task<bool> ReportWithReferenceExists(string reference, CancellationToken ct)
    {
        logger.LogInformation("Checking existence of flood report source with reference: {Reference}.", reference);
        await using var context = await contextFactory.CreateDbContextAsync(ct);
        return await context.FloodReportSources.AnyAsync(frs => frs.Reference == reference, ct);
    }

    public async Task<(bool hasFloodReportSource, bool hasInvestigation, bool hasInvestigationStarted, DateTimeOffset? investigationCreatedUtc)> InvestigationBasicInformation(Guid floodReportSourceId, CancellationToken ct)
    {
        logger.LogInformation("Getting basic investigation details using flood report source ID: {FloodReportSourceId}", floodReportSourceId);

        // In simple terms only 2 fields are needed, StatusId and Investigation.CreatedUtc
        // Calling the standard ReportedByUser method is not efficient as it loads all related tables

        await using var context = await contextFactory.CreateDbContextAsync(ct);

        var result = await context.FloodReportSources
            .AsNoTracking()
            .Where(frs => frs.Id == floodReportSourceId)
            .Include(frs => frs.Investigation)
            .Select(frs => new
            {
                frs.StatusId,
                frs.Investigation,
            })
            .FirstOrDefaultAsync(ct);

        if (result == null)
        {
            logger.LogWarning("No flood report source found for user.");
            return (false, false, false, null);
        }

        var hasInvestigation = false;
        DateTimeOffset? investigationCreatedUtc = null;
        if (result.Investigation != null)
        {
            hasInvestigation = true;
            investigationCreatedUtc = result.Investigation.CreatedUtc;
        }
        return (true, hasInvestigation, HasInvestigationStarted(result.StatusId), investigationCreatedUtc);
    }

    public async Task<Guid?> FindIdByReference(string reference, CancellationToken ct)
    {
        logger.LogInformation("Finding flood report source ID by reference: {Reference}.", reference);

        await using var context = await contextFactory.CreateDbContextAsync(ct);

        Guid? floodReportSourceId = await context.FloodReportSources
            .AsNoTracking()
            .Where(frs => frs.Reference == reference)
            .Select(frs => frs.Id)
            .FirstOrDefaultAsync(ct);

        if (floodReportSourceId is null || floodReportSourceId == Guid.Empty)
        {
            logger.LogWarning("No flood report source found for reference {Reference}.", reference);
        }

        return floodReportSourceId;
    }

    public async Task<Result<FloodReportSource>> Create(EligibilityCheckDto dto, Uri viewUriBase, Customer customer, CancellationToken ct)
    {
        logger.LogInformation("Creating a new flood report source with eligibility check.");

        await using var context = await contextFactory.CreateDbContextAsync(ct);

        // Create eligibility check
        var now = DateTimeOffset.UtcNow;
        var impactDuration = await dto.CalculateImpactDurationHours(context, ct);
        EligibilityCheck eligibilityCheck = dto.ToCreatedEntity(Guid.CreateVersion7(), createdUtc: now, termsAgreed: now, impactDuration);

        // Create flood report source
        var floodReportSource = new FloodReportSource
        {
            Reference = await CreateReference(ct),
            CreatedUtc = now,
            StatusId = RecordStatusIds.New,
            ReportOwnerAccessUntil = now.AddMonths(_gisOptions.AccessTokenIssueDurationMonths),
            EligibilityCheck = eligibilityCheck,
        };

        // Create a message
        FloodReportSourceCreated message = new(
            Buffer: 25,
            floodReportSource.Reference,
            ViewUri: new Uri(viewUriBase, Uri.EscapeDataString(floodReportSource.Reference)),
            eligibilityCheck.ToEligibilityCheckRecord(
                await commonRepository.GetResponsibleOrganisations(eligibilityCheck.Easting, eligibilityCheck.Northing, ct),
                await commonRepository.GetFloodProblemsForCauses(eligibilityCheck, ct)
            ),
            floodReportSource.Investigation is not null,
            floodReportSource.ContactRecords.Count > 0,
            [.. floodReportSource.ContactRecords
                .SelectMany(c => c.SubscribeRecords)
                .Select(s => s.ContactType)
                .Distinct(),
            ],
            customer
        );
        OutboxMessage outboxMessage = new()
        {
            MessageType = nameof(FloodReportSourceCreated),
            Message = JsonSerializer.Serialize(message, _jsonOptions),
            Status = MessageStatus.Pending,
        };

        try
        {
            // Save all changes
            context.FloodReportSources.Add(floodReportSource);
            context.OutboxMessages.Add(outboxMessage);
            await context.SaveChangesAsync(ct);

            return Result<FloodReportSource>.Success(floodReportSource);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating flood report source with eligibility check.");
            return Result<FloodReportSource>.Failure(["Sorry there was a problem saving your flood report. Please try again but if this issue happens again then please report a bug."]);
        }
    }

    public async Task<Result<FloodReportSource?>> Update(Guid eligibilityCheckId, EligibilityCheckDto dto, Guid status, Uri viewUriBase, Customer customer, CancellationToken ct)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);

        // Find the flood report source
        var floodReportSource = await context.FloodReportSources
            .AsNoTracking()
            .Include(frs => frs.EligibilityCheck)
            .FirstOrDefaultAsync(frs => frs.EligibilityCheck != null && frs.EligibilityCheck.Id == eligibilityCheckId, ct);

        if (floodReportSource is null)
        {
            logger.LogWarning("No flood report source found for eligibility check id {EligibilityCheckId}", eligibilityCheckId);
            return Result<FloodReportSource?>.Failure([$"No flood report found for eligibility check id {eligibilityCheckId}."]);
        }
        if (floodReportSource.EligibilityCheck is null)
        {
            logger.LogWarning("No eligibility check found for id {EligibilityCheckId}", eligibilityCheckId);
            return Result<FloodReportSource?>.Failure([$"Eligibility check with id {eligibilityCheckId} not found."]);
        }

        // Update the eligibility check
        var impactDuration = await dto.CalculateImpactDurationHours(context, ct);
        var updatedEligibilityCheck = dto.ToUpdatedEntity(floodReportSource.EligibilityCheck, DateTimeOffset.UtcNow, impactDuration);

        // Create a message
        FloodReportSourceUpdated message = new(
            floodReportSource.Reference,
            ViewUri: new Uri(viewUriBase, Uri.EscapeDataString(floodReportSource.Reference)),
            status,
            EligibilityCheckRecord: null, // Temporary: this is going to be removed
            ActionStatusUpdates: [], // Temporary: this is going to be removed or changed
            Id: floodReportSource.Id,
            customer
        );
        OutboxMessage outboxMessage = new()
        {
            MessageType = nameof(FloodReportSourceUpdated),
            Message = JsonSerializer.Serialize(message, _jsonOptions),
            Status = MessageStatus.Pending,
        };

        // Save all changes
        context.EligibilityChecks.Update(updatedEligibilityCheck);
        context.OutboxMessages.Add(outboxMessage);
        await context.SaveChangesAsync(ct);

        logger.LogInformation("Updated flood report source with eligibility check ID: {EligibilityCheckId}", eligibilityCheckId);
        return Result<FloodReportSource?>.Success(floodReportSource);
    }

    public async Task<Result<FloodReportSource?>> Update(string userId, Guid eligibilityCheckId, EligibilityCheckDto dto, Guid status, Uri viewUriBase, Customer customer, CancellationToken ct)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);

        // Find the users flood report source
        var floodReportSource = await context.ContactRecords
            .AsNoTracking()
            .Where(cr => cr.ContactUserId == userId)
            .SelectMany(cr => cr.FloodReportSources)
            .Include(frs => frs.EligibilityCheck)
            .FirstOrDefaultAsync(frs => frs.EligibilityCheck != null && frs.EligibilityCheck.Id == eligibilityCheckId, ct);

        if (floodReportSource is null)
        {
            logger.LogWarning("No flood report source found for user and eligibility check id {EligibilityCheckId}", eligibilityCheckId);
            return Result<FloodReportSource?>.Failure([$"No flood report found for eligibility check id {eligibilityCheckId}."]);
        }
        if (floodReportSource.EligibilityCheck is null)
        {
            logger.LogWarning("No eligibility check found for user and id {EligibilityCheckId}", eligibilityCheckId);
            return Result<FloodReportSource?>.Failure([$"Eligibility check with id {eligibilityCheckId} not found."]);
        }

        // Update the users eligibility check
        var impactDuration = await dto.CalculateImpactDurationHours(context, ct);
        var updatedEligibilityCheck = dto.ToUpdatedEntity(floodReportSource.EligibilityCheck, DateTimeOffset.UtcNow, impactDuration);

        // Create a message
        FloodReportSourceUpdated message = new(
            floodReportSource.Reference,
            ViewUri: new Uri(viewUriBase, Uri.EscapeDataString(floodReportSource.Reference)),
            status,
            EligibilityCheckRecord: null, // Temporary: this is going to be removed
            ActionStatusUpdates: [], // Temporary: this is going to be removed or changed
            Id: floodReportSource.Id,
            customer
        );
        OutboxMessage outboxMessage = new()
        {
            MessageType = nameof(FloodReportSourceUpdated),
            Message = JsonSerializer.Serialize(message, _jsonOptions),
            Status = MessageStatus.Pending,
        };

        // Save all changes
        context.EligibilityChecks.Update(updatedEligibilityCheck);
        context.OutboxMessages.Add(outboxMessage);
        await context.SaveChangesAsync(ct);

        logger.LogInformation("Updated users flood report source with eligibility check id {EligibilityCheckId}", eligibilityCheckId);
        return Result<FloodReportSource?>.Success(floodReportSource);
    }

    public async Task<Result<FloodReportSource?>> Update(string reference, Guid statusId, Uri? investigationUrl, CancellationToken ct)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);

        // Find the users flood report source
        var floodReportSource = await context.FloodReportSources
            .Include(frs => frs.ContactRecords)
                .ThenInclude(cr => cr.SubscribeRecords)
            .IgnoreAutoIncludes()
            .FirstOrDefaultAsync(frs => frs.Reference == reference, ct);

        if (floodReportSource is null)
        {
            logger.LogWarning("No flood report source found for reference {Reference}", reference);
            return Result<FloodReportSource?>.Failure([$"No flood report found for reference {reference}."]);
        }

        floodReportSource.StatusId = statusId;
        context.Update(floodReportSource);

        // email notifications
        if (statusId == RecordStatusIds.ActionNeeded)
        {
            if (investigationUrl is null)
            {
                logger.LogWarning("Investigation URL is null for flood report source reference {Reference}", reference);
                return Result<FloodReportSource?>.Failure(["The investigation URL was not provided for notification."]);
            }

            var owner = floodReportSource.ContactRecords
                            .SelectMany(contact => contact.SubscribeRecords)
                            .FirstOrDefault(subscription => subscription.IsRecordOwner && !string.IsNullOrWhiteSpace(subscription.EmailAddress));

            if (owner is null)
            {
                logger.LogWarning(
                    "Cannot send investigation request: report {Reference} does not have exactly one owner with an email address.",
                    reference);

                return Result<FloodReportSource?>.Failure(["The report owner could not be identified for notification."]);
            }

            InvestigationRequestNotification notification = new()
            {
                EmailAddress = owner.EmailAddress,
                FromDevelopment = environment.IsDevelopment(),
                DisplayName = owner.ContactName,
                InvestigationUrl = investigationUrl,
                RecordReference = floodReportSource.Reference,
                ReportDate = floodReportSource.CreatedUtc.GdsReadable(),
            };

            GovNotifyMessage govNotifyMessage = new()
            {
                MessageType = nameof(InvestigationRequestNotification),
                Message = JsonSerializer.Serialize(notification, _jsonOptions),
                Status = MessageStatus.Pending,
            };

            context.GovNotifyMessages.Add(govNotifyMessage);

            // TODO - Do we need to send carbon copies here?
            //var carbonCopies = floodReportSource.ContactRecords
            //                .Where(contact => !string.IsNullOrWhiteSpace(contact.ContactUserId))
            //                .SelectMany(contact => contact.SubscribeRecords)
            //                .Where(subscription => !subscription.IsRecordOwner)
            //                .Take(2)
            //                .ToArray();

            //if (carbonCopies.Length > 0)
            //{
            //    await govNotifyEmailSender.SendInvestigationRequestNotificationCarbonCopy(
            //        floodReportSource.Reference,
            //        carbonCopies.Select(cc => cc.EmailAddress).ToArray(),
            //        floodReportSource.Id,
            //        floodReportSource.CreatedUtc
            //    );
            //}
        }

        await context.SaveChangesAsync(ct);
   

        logger.LogInformation("Updated flood report source for reference {Reference}", reference);
        return Result<FloodReportSource?>.Success(floodReportSource);
    }

    public async Task<EligibilityResult> CalculateEligibilityWithReference(string reference, CancellationToken ct)
    {
        logger.LogInformation("Calculating eligibility for flood report source reference {Reference}", reference);

        await using var context = await contextFactory.CreateDbContextAsync(ct);

        var floodReportSource = await context.FloodReportSources
            .AsNoTracking()
            .Include(frs => frs.ContactRecords)
            .Include(frs => frs.EligibilityCheck)
            .Where(frs => frs.Reference == reference)
            .FirstOrDefaultAsync(ct);

        if (floodReportSource is null)
        {
            logger.LogWarning("No flood report source found for reference {Reference}", reference);
            throw new InvalidOperationException($"No flood report found for reference {reference}");
        }

        if (floodReportSource.EligibilityCheck is null)
        {
            logger.LogWarning("No eligibility check found for flood report source reference {Reference}", reference);
            throw new InvalidOperationException($"No eligibility check found for flood report reference {reference}");
        }

        var responsibleOrganisations = await commonRepository
                .GetResponsibleOrganisations(floodReportSource.EligibilityCheck.Easting, floodReportSource.EligibilityCheck.Northing, ct);

        return new EligibilityResult
        {
            HasContactInformation = floodReportSource.ContactRecords.Count > 0,
            FloodInvestigation = floodReportSource.EligibilityCheck.IsInternal ? EligibilityOptions.Conditional : EligibilityOptions.None,
            ResponsibleOrganisations = responsibleOrganisations,
            FloodReportSourceId = floodReportSource.Id,

            // These don't have any logic yet
            IsEmergencyResponse = false,
            Section19Url = null,
            Section19 = EligibilityOptions.None,
            PropertyProtection = EligibilityOptions.None,
            GrantApplication = EligibilityOptions.None,
        };
    }

    public bool HasInvestigationStarted(Guid status)
    {
        return status == RecordStatusIds.ActionNeeded;
    }

    private const string CrockfordAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    private static string GenerateReferenceId()
    {
        var bytes = RandomNumberGenerator.GetBytes(5); // 40 bits
        ulong value = ((ulong)bytes[0] << 32) | ((ulong)bytes[1] << 24) |
                      ((ulong)bytes[2] << 16) | ((ulong)bytes[3] << 8) | bytes[4];

        Span<char> chars = stackalloc char[8];
        for (int i = 7; i >= 0; i--)
        {
            chars[i] = CrockfordAlphabet[(int)(value & 0x1F)];
            value >>= 5;
        }
        return new string(chars);
    }

    public async Task<bool> Exists(string userId, Guid floodReportSourceId, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.ContactRecords
            .AsNoTracking()
            .Where(cr => cr.ContactUserId == userId)
            .SelectMany(cr => cr.FloodReportSources)
            .AnyAsync(frs => frs.Id == floodReportSourceId, cancellationToken);
    }
}
