using FloodOnlineReportingTool.Database.Models.Contact.Subscribe;
using FloodOnlineReportingTool.Database.Models.ResultModels;

namespace FloodOnlineReportingTool.Database.Repositories;

public interface ISubscribeRecordRepository
{
    /// <summary>
    /// Count the number of subscribe records
    /// </summary>
    Task<int> Count(CancellationToken cancellationToken);

    /// <summary>
    /// Count the number of subscribe records for a contact record
    /// </summary>
    Task<int> Count(Guid contactRecordId, CancellationToken cancellationToken);

    /// <summary>
    /// Count the number of subscribe records for the user ID
    /// </summary>
    Task<int> Count(string userId, CancellationToken cancellationToken);

    /// <summary>
    /// Does the subscribe record exist using the ID
    /// </summary>
    Task<bool> Exists(Guid subscribeRecordId, CancellationToken cancellationToken);

    /// <summary>
    /// Get all the subscription records for a contact record
    /// </summary>
    Task<IReadOnlyCollection<SubscribeRecord>> GetAll(Guid contactRecordId, CancellationToken cancellationToken);

    /// <summary>
    /// Get all the subscription records
    /// </summary>
    Task<IReadOnlyCollection<SubscribeRecord>> GetAll(CancellationToken cancellationToken);

    /// <summary>
    /// Get a subscription record by subscription ID
    /// </summary>
    Task<SubscribeRecord?> Get(Guid subscriptionId, CancellationToken cancellationToken);

    /// <summary>
    /// Gets a subscribe record by the contact record ID and subscribe record ID
    /// </summary>
    Task<SubscribeRecord?> Get(Guid contactRecordId, Guid subscribeRecordId, CancellationToken cancellationToken);

    /// <summary>
    /// Get the report owner subscribe records associated with a flood report source
    /// </summary>
    /// <returns></returns>
    Task<SubscribeRecord?> GetReportOwnerContactByReport(Guid floodReportSourceId, CancellationToken cancellationToken);

    /// <summary>
    /// Creates a contact subscription record
    /// </summary>
    /// <returns>
    ///     <para>A result pattern with the created subscribe record, or a list of errors.</para>
    ///     <para>This record will be linked to a contact record once completed. Unlinked records will be deleted after retention date.</para>
    /// </returns>
    Task<Result<SubscribeRecord>> Create(Guid contactRecordId, SubscribeRecordDto subscribeRecordDto, string? userEmail, bool userPresent, CancellationToken cancellationToken);

    /// <summary>
    /// Updates a subscription record if its verification state has not changed since it was loaded.
    /// </summary>
    /// <returns>A result pattern with the updated subscribe record, or a list of errors.</returns>
    Task<Result<SubscribeRecord>> Update(SubscribeRecord originalRecord, SubscribeRecordDto subscribeRecordDto, string? verifiedOwnerEmail, CancellationToken cancellationToken);

    /// <summary>
    /// This updates the verification code and expiry on a subscription record
    /// </summary>
    /// <returns>A result pattern indicating success, or a list of errors.</returns>
    Task<Result<SubscribeRecord>> UpdateVerificationCode(SubscribeRecord subscriptionRecord, bool userPresent, CancellationToken cancellationToken);
    
    /// <summary>
    /// This updates the verification status on a subscription record
    /// </summary>
    /// <returns>A result pattern indicating success, or a list of errors.</returns>
    Task<Result<SubscribeRecord>> UpdateVerificationStatus(Guid subscribeRecordId, bool isEmailVerified, CancellationToken cancellationToken);
    
    /// <summary>
    /// Deletes a subscription record by its ID
    /// </summary>
    /// <returns>A result pattern indicating success, or a list of errors.</returns>
    Task<DeleteResult<SubscribeRecord>> Delete(Guid subscribeRecordId, CancellationToken cancellationToken);

    /// <summary>
    /// Cancels a pending additional-contact invitation and removes the contact.
    /// </summary>
    Task<bool> CancelInvitation(Guid subscribeRecordId, Guid contactRecordId, CancellationToken cancellationToken);

    /// <summary>
    /// Removes an expired invitation if it still belongs to the report owner and its expiry has not changed.
    /// </summary>
    Task<bool> DeleteExpiredInvitation(Guid subscribeRecordId, Guid contactRecordId, Guid floodReportSourceId,
        string userId, DateTimeOffset expiry, CancellationToken cancellationToken);

    /// <summary>
    /// Accepts or declines an unexpired additional-contact invitation, consuming its verification code.
    /// </summary>
    Task<bool> RespondToInvitation(Guid subscribeRecordId, int verificationCode, bool accept, CancellationToken cancellationToken);

    /// <summary>
    /// Verifies a subscription record
    /// </summary>
    Task<bool> Verify(Guid subscribeRecordId, int verificationCode, CancellationToken cancellationToken);
}
