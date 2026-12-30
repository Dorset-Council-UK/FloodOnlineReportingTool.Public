using FloodOnlineReportingTool.Database.DbContexts;
using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;
using FloodOnlineReportingTool.Database.Models.ResultModels;
using FloodOnlineReportingTool.Database.Services;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Cryptography;

namespace FloodOnlineReportingTool.Database.Repositories;

public class SubscribeRecordRepository(
    IDbContextFactory<PublicDbContext> contextFactory,
    IUserContext userContext
) : ISubscribeRecordRepository
{
    private const int VerificationExpiryMinutesUserPresent = 30;
    private const int VerificationExpiryMinutesUserNotPresent = 4320; // 3 days
    private const int RedactionDelayMinutes = 31;

    public async Task<int> Count(CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.ContactSubscribeRecords.CountAsync(cancellationToken);
    }

    public async Task<int> Count(Guid contactRecordId, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.ContactSubscribeRecords.CountAsync(sr => sr.ContactRecordId == contactRecordId, cancellationToken);
    }

    public async Task<int> Count(string userId, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.ContactSubscribeRecords
            .Include(sr => sr.ContactRecord)
            .CountAsync(sr => sr.ContactRecord != null && sr.ContactRecord.ContactUserId == userId, cancellationToken);
    }

    public async Task<bool> Exists(Guid subscribeRecordId, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.ContactSubscribeRecords.AnyAsync(sr => sr.Id == subscribeRecordId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<SubscribeRecord>> GetAll(Guid contactRecordId, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.ContactSubscribeRecords
            .AsNoTracking()
            .Where(sr => sr.ContactRecordId == contactRecordId)
            .OrderByDescending(sr => sr.CreatedUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<SubscribeRecord>> GetAll(CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.ContactSubscribeRecords
            .AsNoTracking()
            .OrderByDescending(sr => sr.CreatedUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<SubscribeRecord?> Get(Guid subscriptionId, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.ContactSubscribeRecords
            .AsNoTracking()
            .Where(sr => sr.Id == subscriptionId)
            .Include(sr => sr.ContactRecord)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<SubscribeRecord?> Get(Guid contactRecordId, Guid subscribeRecordId, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.ContactSubscribeRecords
            .AsNoTracking()
            .Where(sr => sr.ContactRecordId == contactRecordId && sr.Id == subscribeRecordId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<SubscribeRecord?> GetReportOwnerContactByReport(Guid floodReportId, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var floodReportSource = await context.FloodReportSources
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Include(fr => fr.ContactRecords.OrderBy(cr => cr.Id))
                .ThenInclude(cr => cr.SubscribeRecords)
            .FirstOrDefaultAsync(fr => fr.Id == floodReportId, cancellationToken);

        if (floodReportSource is null)
        {
            return null;
        }

        var ownerSubscribeRecord = floodReportSource.ContactRecords
            .SelectMany(cr => cr.SubscribeRecords)
            .RoleBasedFilterPersonalData(userContext.CanViewPersonalData)
            .FirstOrDefault(sr => sr.IsRecordOwner);

        return ownerSubscribeRecord ?? null;
    }

    public async Task<Result<SubscribeRecord>> Create(Guid contactRecordId, SubscribeRecordDto subscribeRecordDto, string? userEmail, bool userPresent, CancellationToken cancellationToken)
    {
        // Additional contacts must consent even when their address matches the report owner's.
        bool isEmailVerified = subscribeRecordDto.IsRecordOwner && !string.IsNullOrWhiteSpace(userEmail) &&
            string.Equals(userEmail, subscribeRecordDto.EmailAddress, StringComparison.OrdinalIgnoreCase);

        await using var strategyContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var strategy = strategyContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var transaction = subscribeRecordDto.IsRecordOwner
                ? null
                : await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

            if (!subscribeRecordDto.IsRecordOwner && await context.ContactSubscribeRecords
                .CountAsync(record => record.ContactRecordId == contactRecordId && !record.IsRecordOwner, cancellationToken) >= 2)
            {
                return Result<SubscribeRecord>.Failure(["You can add up to two additional contacts."]);
            }

            // Only allow 1 instance of each type of contact to be created
            var contactTypeAlreadyExists = await context.ContactSubscribeRecords
                .Where(sr => sr.ContactRecordId == contactRecordId && sr.ContactType == subscribeRecordDto.ContactType)
                .AnyAsync(cancellationToken);
            if (contactTypeAlreadyExists)
            {
                return Result<SubscribeRecord>.Failure([$"A contact record of type {subscribeRecordDto.ContactType} already exists for the user"]);
            }

            SubscribeRecord newSubscription = new()
            {
                ContactRecordId = contactRecordId,
                ContactType = subscribeRecordDto.ContactType,
                ContactName = subscribeRecordDto.ContactName,
                EmailAddress = subscribeRecordDto.EmailAddress,
                PhoneNumber = subscribeRecordDto.PhoneNumber,
                IsEmailVerified = isEmailVerified,
                IsSubscribed = false,
                IsRecordOwner = subscribeRecordDto.IsRecordOwner,
                CreatedUtc = DateTimeOffset.UtcNow,
                VerificationCode = RandomNumberGenerator.GetInt32(100000, 1000000),
                VerificationExpiryUtc = DateTimeOffset.UtcNow.AddMinutes(userPresent ? VerificationExpiryMinutesUserPresent : VerificationExpiryMinutesUserNotPresent),
                RedactionDate = DateTimeOffset.UtcNow.AddMinutes(RedactionDelayMinutes),
            };

            context.ContactSubscribeRecords.Add(newSubscription);
            await context.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return Result<SubscribeRecord>.Success(newSubscription);
        });
    }

    public async Task<Result<SubscribeRecord>> Update(SubscribeRecord originalRecord, SubscribeRecordDto subscribeRecordDto, string? verifiedOwnerEmail, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var subscribeRecordId = originalRecord.Id;

        var subscribeRecord = await context.ContactSubscribeRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(sr => sr.Id == subscribeRecordId, cancellationToken);
        if (subscribeRecord is null)
        {
            return Result<SubscribeRecord>.Failure([$"Cannot update subscription record. No subscription record found for ID {subscribeRecordId}"]);
        }

        if (!subscribeRecord.IsRecordOwner && !subscribeRecord.IsEmailVerified)
        {
            return Result<SubscribeRecord>.Failure(["This contact cannot be changed while verification is pending. Cancel the invitation and add the contact again."]);
        }

        if (subscribeRecord.IsRecordOwner != originalRecord.IsRecordOwner ||
            subscribeRecord.IsEmailVerified != originalRecord.IsEmailVerified ||
            subscribeRecord.IsSubscribed != originalRecord.IsSubscribed ||
            !string.Equals(subscribeRecord.EmailAddress, originalRecord.EmailAddress, StringComparison.Ordinal) ||
            subscribeRecord.VerificationCode != originalRecord.VerificationCode ||
            subscribeRecord.VerificationExpiryUtc != originalRecord.VerificationExpiryUtc)
        {
            return Result<SubscribeRecord>.Failure(["The contact changed while it was being edited. Return to the contacts page and try again."]);
        }

        var contactTypeAlreadyExists = await context.ContactSubscribeRecords
            .Where(sr => sr.ContactRecordId == subscribeRecord.ContactRecordId && sr.ContactType == subscribeRecordDto.ContactType && sr.Id != subscribeRecordId)
            .AnyAsync(cancellationToken);
        if (contactTypeAlreadyExists)
        {
            return Result<SubscribeRecord>.Failure([$"A contact record of type {subscribeRecordDto.ContactType} already exists"]);
        }

        // Determine if the email has changed; if it has, we need to reset the verified status
        bool emailChanged = !string.Equals(subscribeRecord.EmailAddress, subscribeRecordDto.EmailAddress, StringComparison.OrdinalIgnoreCase);
        var isEmailVerified = (!emailChanged && subscribeRecord.IsEmailVerified) ||
            (subscribeRecord.IsRecordOwner && !string.IsNullOrWhiteSpace(verifiedOwnerEmail) &&
             string.Equals(verifiedOwnerEmail, subscribeRecordDto.EmailAddress, StringComparison.OrdinalIgnoreCase));

        bool needsInvitation = emailChanged && !subscribeRecord.IsRecordOwner;
        int? verificationCode = needsInvitation ? RandomNumberGenerator.GetInt32(100000, 1000000) : subscribeRecord.VerificationCode;
        DateTimeOffset? verificationExpiry = needsInvitation ? DateTimeOffset.UtcNow.AddMinutes(VerificationExpiryMinutesUserNotPresent) : subscribeRecord.VerificationExpiryUtc;
        bool isSubscribed = needsInvitation ? false : subscribeRecord.IsSubscribed;

        var affected = await context.ContactSubscribeRecords
            .Where(sr => sr.Id == subscribeRecordId && sr.IsRecordOwner == subscribeRecord.IsRecordOwner &&
                sr.IsEmailVerified == subscribeRecord.IsEmailVerified && sr.EmailAddress == subscribeRecord.EmailAddress &&
                sr.IsSubscribed == subscribeRecord.IsSubscribed && sr.VerificationCode == subscribeRecord.VerificationCode &&
                sr.VerificationExpiryUtc == subscribeRecord.VerificationExpiryUtc)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(sr => sr.ContactType, subscribeRecordDto.ContactType)
                .SetProperty(sr => sr.IsEmailVerified, isEmailVerified)
                .SetProperty(sr => sr.EmailAddress, subscribeRecordDto.EmailAddress)
                .SetProperty(sr => sr.ContactName, subscribeRecordDto.ContactName)
                .SetProperty(sr => sr.PhoneNumber, subscribeRecordDto.PhoneNumber)
                .SetProperty(sr => sr.IsSubscribed, isSubscribed)
                .SetProperty(sr => sr.VerificationCode, verificationCode)
                .SetProperty(sr => sr.VerificationExpiryUtc, verificationExpiry), cancellationToken);
        if (affected != 1)
        {
            return Result<SubscribeRecord>.Failure(["The contact changed while it was being saved. Return to the contacts page and try again."]);
        }

        subscribeRecord.ContactType = subscribeRecordDto.ContactType;
        subscribeRecord.IsEmailVerified = isEmailVerified;
        subscribeRecord.EmailAddress = subscribeRecordDto.EmailAddress;
        subscribeRecord.ContactName = subscribeRecordDto.ContactName;
        subscribeRecord.PhoneNumber = subscribeRecordDto.PhoneNumber;
        subscribeRecord.IsSubscribed = isSubscribed;
        subscribeRecord.VerificationCode = verificationCode;
        subscribeRecord.VerificationExpiryUtc = verificationExpiry;
        return Result<SubscribeRecord>.Success(subscribeRecord);
    }

    public async Task<Result<SubscribeRecord>> UpdateVerificationCode(SubscribeRecord subscriptionRecord, bool userPresent, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        int code = RandomNumberGenerator.GetInt32(100000, 1000000);
        var expiry = DateTimeOffset.UtcNow.AddMinutes(userPresent ? VerificationExpiryMinutesUserPresent : VerificationExpiryMinutesUserNotPresent);
        var affected = await context.ContactSubscribeRecords
            .Where(sr => sr.Id == subscriptionRecord.Id && sr.IsRecordOwner && !sr.IsEmailVerified &&
                sr.VerificationCode == subscriptionRecord.VerificationCode && sr.EmailAddress == subscriptionRecord.EmailAddress)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(sr => sr.VerificationCode, code)
                .SetProperty(sr => sr.VerificationExpiryUtc, expiry), cancellationToken);
        if (affected != 1)
        {
            return Result<SubscribeRecord>.Failure(["Verification cannot be resent for this contact."]);
        }

        subscriptionRecord.VerificationCode = code;
        subscriptionRecord.VerificationExpiryUtc = expiry;
        return Result<SubscribeRecord>.Success(subscriptionRecord);
    }

    public async Task<Result<SubscribeRecord>> UpdateVerificationStatus(Guid subscribeRecordId, bool isEmailVerified, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var affected = await context.ContactSubscribeRecords
            .Where(sr => sr.Id == subscribeRecordId && (sr.IsRecordOwner || (sr.IsEmailVerified && sr.VerificationCode == null)))
            .ExecuteUpdateAsync(setters => setters.SetProperty(sr => sr.IsEmailVerified, isEmailVerified), cancellationToken);
        if (affected != 1)
        {
            return Result<SubscribeRecord>.Failure([$"Cannot update verification status for subscription {subscribeRecordId} while verification is pending or the contact is missing."]);
        }

        var subscribeRecord = await context.ContactSubscribeRecords.AsNoTracking()
            .FirstOrDefaultAsync(sr => sr.Id == subscribeRecordId, cancellationToken);
        if (subscribeRecord is null)
        {
            return Result<SubscribeRecord>.Failure([$"Subscription {subscribeRecordId} was deleted after its verification status was updated."]);
        }
        return Result<SubscribeRecord>.Success(subscribeRecord);
    }

    public async Task<DeleteResult<SubscribeRecord>> Delete(Guid subscribeRecordId, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        
        var subscribeRecord = await context.ContactSubscribeRecords.FindAsync([subscribeRecordId], cancellationToken);
        if (subscribeRecord is null)
        {
            return DeleteResult<SubscribeRecord>.Failure([$"No subscription record found"]);
        }

        context.ContactSubscribeRecords.Remove(subscribeRecord);
        await context.SaveChangesAsync(cancellationToken);

        return DeleteResult<SubscribeRecord>.Success();
    }


    public async Task<bool> CancelInvitation(Guid subscribeRecordId, Guid contactRecordId, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var affected = await context.ContactSubscribeRecords
            .Where(subscription => subscription.Id == subscribeRecordId && subscription.ContactRecordId == contactRecordId &&
                !subscription.IsRecordOwner && !subscription.IsEmailVerified)
            .ExecuteDeleteAsync(cancellationToken);
        return affected == 1;
    }

    public async Task<bool> DeleteExpiredInvitation(Guid subscribeRecordId, Guid contactRecordId, Guid floodReportSourceId,
        string userId, DateTimeOffset expiry, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var affected = await context.ContactSubscribeRecords
            .Where(subscription => subscription.Id == subscribeRecordId && subscription.ContactRecordId == contactRecordId &&
                !subscription.IsRecordOwner && !subscription.IsEmailVerified &&
                subscription.VerificationExpiryUtc == expiry && subscription.VerificationExpiryUtc <= now &&
                subscription.ContactRecord != null && subscription.ContactRecord.ContactUserId == userId &&
                subscription.ContactRecord.FloodReportSources.Any(report => report.Id == floodReportSourceId) &&
                subscription.ContactRecord.SubscribeRecords.Any(owner => owner.IsRecordOwner))
            .ExecuteDeleteAsync(cancellationToken);
        return affected == 1;
    }

    public async Task<bool> RespondToInvitation(Guid subscribeRecordId, int verificationCode, bool accept, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var pending = context.ContactSubscribeRecords.Where(subscription => subscription.Id == subscribeRecordId &&
            !subscription.IsRecordOwner && !subscription.IsEmailVerified &&
            subscription.VerificationCode == verificationCode && subscription.VerificationExpiryUtc > DateTimeOffset.UtcNow);

        var affected = accept
            ? await pending.ExecuteUpdateAsync(setters => setters
                .SetProperty(subscription => subscription.IsEmailVerified, true)
                .SetProperty(subscription => subscription.IsSubscribed, true)
                .SetProperty(subscription => subscription.VerificationCode, (int?)null)
                .SetProperty(subscription => subscription.VerificationExpiryUtc, (DateTimeOffset?)null), cancellationToken)
            : await pending.ExecuteDeleteAsync(cancellationToken);

        return affected == 1;
    }

    public async Task<bool> Verify(Guid subscribeRecordId, int verificationCode, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var subscribeRecord = await context.ContactSubscribeRecords.FindAsync([subscribeRecordId], cancellationToken);
        if (subscribeRecord is null)
        {
            return false;
        }

        if (subscribeRecord.IsRecordOwner && subscribeRecord.VerificationCode == verificationCode && subscribeRecord.VerificationExpiryUtc > DateTimeOffset.UtcNow)
        {
            // Mark as verified
            subscribeRecord.IsEmailVerified = true;
            subscribeRecord.VerificationCode = null;
            subscribeRecord.VerificationExpiryUtc = null;

            context.ContactSubscribeRecords.Update(subscribeRecord);
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }

        return false;
    }
}
