using FloodOnlineReportingTool.Public.Options;
using FloodOnlineReportingTool.Database.Options;
using FloodOnlineReportingTool.Database.Services;
using FloodOnlineReportingTool.Public.Models.Order;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Options;
using Notify.Client;
using System.Globalization;
using System.Security.Claims;

namespace FloodOnlineReportingTool.Public.Services;

internal class GovNotifyEmailSender(
    ILogger<GovNotifyEmailSender> logger,
    IOptions<GovNotifyOptions> options,
    IOptions<PublicSiteOptions> publicSiteOptions,
    IOptions<GISOptions> gisOptions,
    IWebHostEnvironment environment,
    NotificationClient notificationClient,
    AuthenticationStateProvider authenticationStateProvider
) : IGovNotifyEmailSender
{
    private readonly GovNotifyOptions _govNotifyOptions = options.Value;
    private readonly Uri _publicSiteBaseUrl = new(publicSiteOptions.Value.BaseUrl, $"{gisOptions.Value.PathBase.Trim('/')}/");

    /// <summary>
    ///     <para>Send an email to the specified email address via GovNotify.</para>
    ///     <para>If there is a problem pass the exception back up.</para>
    /// </summary>
    /// <remarks>
    /// Error codes are documented at <see href="https://docs.notifications.service.gov.uk/net.html#send-an-email-error-codes">Error Codes</see>
    /// </remarks>
    private async Task<string> SendEmail(string emailAddress, string templateId, Dictionary<string, dynamic>? personalisation, string? clientReference = null, string? emailReplyToId = null, string? oneClickUnsubscribeURL = null)
    {
        var response = await notificationClient
            .SendEmailAsync(emailAddress, templateId, personalisation, clientReference, emailReplyToId, oneClickUnsubscribeURL);

        logger.LogInformation("Email sent with GovNotify response ID {ResponseId}", response.id);

        return response.id;
    }

    private string DorsetExplorerUrl(int zoom, double easting, double northing)
    {
        var host = environment.IsDevelopment() ? "https://gi-staging.dorsetcouncil.gov.uk/dorsetexplorer" : "https://gi.dorsetcouncil.gov.uk/dorsetexplorer";
        return string.Create(CultureInfo.InvariantCulture, $"{host}#map={zoom}/{easting}/{northing}/0/27700");
    }

    private async Task<string> GetUsermailAddress()
    {
        var authState = await authenticationStateProvider.GetAuthenticationStateAsync();
        if (authState is not null)
        {
            var user = authState.User;
            if (environment.IsDevelopment() && user.Identity?.IsAuthenticated == true)
            {
                return user.Email;
            }

        }
        return "";
    }

    public async Task<string> SendTestNotification(string targetEmail, string testMessage, CancellationToken ct)
    {
        var personalisation = new Dictionary<string, dynamic>(StringComparer.CurrentCulture)
        {
            { "from_development", environment.IsDevelopment() },
            { "test_message", testMessage },
        };

        return await SendEmail(targetEmail, _govNotifyOptions.Templates.TestNotification, personalisation);
    }

    // Report submitted notifications

    /// <summary>
    /// This triggers an email when the report has been submitted and is a summary of the flood report. 
    /// It also give the user a link to edit details if needed.
    /// </summary>
    public async Task<string> SendReportSubmittedNotification(bool isRecordOwner, bool canEdit, string recordReference, string contactType, string contactDisplayName, string contactEmail, string locationDescription, double easting, double northing, DateTimeOffset reportDate)
    {
        var personalisation = new Dictionary<string, dynamic>(StringComparer.CurrentCulture)
        {
            { "from_development", environment.IsDevelopment() },
            { "record_owner", isRecordOwner },
            { "can_edit", canEdit },
            { "contact_type", contactType  },
            { "display_name", contactDisplayName },
            { "contactEmail", contactEmail },
            { "record_reference", recordReference },
            { "edit_url", $"[edit your report]({new Uri(_publicSiteBaseUrl, $"{FloodReportPages.Details.Url}/{Uri.EscapeDataString(recordReference)}").AbsoluteUri})" },
            { "flood_location_url", $"[on Dorset Explorer]({DorsetExplorerUrl(17, easting, northing)})" },
            { "location_description", locationDescription},
            { "report_date", reportDate.GdsReadable() },
        };
        var emailAddress = contactEmail;
        if (emailAddress == null)
        {
            return string.Empty;
        }
        return await SendEmail(emailAddress, _govNotifyOptions.Templates.ReportSubmitted, personalisation);
    }

    public async Task<string> SendReportSubmittedCopyNotification(string recordReference, string contactType, string contactDisplayName, string contactEmail, string locationDescription, double easting, double northing, DateTimeOffset reportDate)
    {
        var personalisation = new Dictionary<string, dynamic>(StringComparer.CurrentCulture)
        {
            { "from_development", environment.IsDevelopment() },
            { "contact_type", contactType  },
            { "display_name", contactDisplayName },
            { "contactEmail", contactEmail },
            { "record_reference", recordReference },
            { "edit_url", $"[edit your report]({new Uri(_publicSiteBaseUrl, $"{FloodReportPages.Details.Url}/{Uri.EscapeDataString(recordReference)}").AbsoluteUri})" },
            { "flood_location_url", $"[on Dorset Explorer]({DorsetExplorerUrl(17, easting, northing)})" },
            { "location_description", locationDescription},
            { "report_date", reportDate.GdsReadable() },
        };
        var emailAddress = contactEmail;
        if (emailAddress == null)
        {
            return string.Empty;
        }
        return await SendEmail(emailAddress, _govNotifyOptions.Templates.ReportSubmittedCopy, personalisation);

    }

    /// <summary>
    /// This triggers an email when the user needs to fill in further details for a full flood investigation.
    /// </summary>
    public async Task<string> SendInvestigationRequestNotification(string recordReference, string contactDisplayName, string contactEmail, Guid recordGuid, DateTimeOffset reportDate)
    {
        var personalisation = new Dictionary<string, dynamic>(StringComparer.CurrentCulture)
        {
            { "from_development", environment.IsDevelopment() },
            { "display_name", contactDisplayName },
            { "contactEmail", contactEmail },
            { "record_reference", recordReference },
            { "investigation_url", $"[Tell us more about the flood]({new Uri(_publicSiteBaseUrl, $"{InvestigationPages.Home.Url}/{recordGuid:D}").AbsoluteUri})" },
            { "report_date", reportDate.GdsReadable() },
        };
        var emailAddress = contactEmail;
        if (emailAddress == null)
        {
            return string.Empty;
        }
        return await SendEmail(emailAddress, _govNotifyOptions.Templates.RequestFullReport, personalisation);
    }

    // Account notifications

    /// <summary>
    /// This triggers an email to ask the user or contact to verify their email address.
    /// </summary>
    /// <returns></returns>
    public async Task<string> SendEmailVerificationNotification(string contactEmail, string contactDisplayName, int? verificationCode, DateTimeOffset verificationExpiryUtc)
    {
        if (verificationCode is null)
        {
            return string.Empty;
        }

        var personalisation = new Dictionary<string, dynamic>(StringComparer.CurrentCulture)
        {
            { "from_development", environment.IsDevelopment() },
            { "contactDisplayName", contactDisplayName },
            { "VerifyCode", verificationCode },
            { "VerifyUntil", verificationExpiryUtc },
        };

        var emailAddress = contactEmail;
        if (emailAddress == null)
        {
            return string.Empty;
        }
        return await SendEmail(emailAddress, _govNotifyOptions.Templates.VerifyEmailAddress, personalisation);
    }

    /// <summary>
    /// This triggers an email to ask the user or contact to verify their email address by link.
    /// </summary>
    /// <returns></returns>
    public async Task<string> SendEmailVerificationLinkNotification(string contactEmail, string contactDisplayName, string requesterName, string verificationLink, DateTimeOffset verificationExpiryUtc)
    {
        var personalisation = new Dictionary<string, dynamic>(StringComparer.CurrentCulture)
        {
            { "from_development", environment.IsDevelopment() },
            { "contactDisplayName", contactDisplayName },
            { "requesterName", requesterName },
            { "VerifyLink", verificationLink },
            { "VerifyUntil", verificationExpiryUtc },
        };

        var emailAddress = contactEmail;
        if (emailAddress == null)
        {
            return string.Empty;
        }
        return await SendEmail(emailAddress, _govNotifyOptions.Templates.VerifyEmailLinkAddress, personalisation);
    }

    /// <summary>
    /// Sends an email verification code to an additional contact; it does not provide sign-in access.
    /// </summary>
    /// <returns></returns>
    public async Task<string> SendEmailVerificationLinkNotification(string contactEmail, string contactDisplayName, int? verificationCode, DateTimeOffset verificationExpiryUtc)
    {
        if (verificationCode is null)
        {
            return string.Empty;
        }

        var personalisation = new Dictionary<string, dynamic>(StringComparer.CurrentCulture)
        {
            { "from_development", environment.IsDevelopment() },
            { "contactDisplayName", contactDisplayName },
            { "VerifyCode", verificationCode },
            { "VerifyUntil", verificationExpiryUtc },
        };

        var emailAddress = contactEmail;
        if (emailAddress == null)
        {
            return string.Empty;
        }
        return await SendEmail(emailAddress, _govNotifyOptions.Templates.VerifyEmailLinkAddress, personalisation);
    }

    // Contact notifications

    // TODO: Update this notification template as required - should include instructions in case this was not intended as deletion removes the ability to self fix.
    /// <summary>
    /// This triggers an email to notify a contact that their details have been deleted.
    /// </summary>
    public async Task<string> SendContactDeletedNotification(string contactType, string contactEmail, string contactDisplayName, string recordReference)
    {
        var personalisation = new Dictionary<string, dynamic>(StringComparer.CurrentCulture)
        {
            { "from_development", environment.IsDevelopment() },
            { "recordReference", recordReference },
            { "contactDisplayName", contactDisplayName },
            { "contactType", contactType },
        };

        var emailAddress = await GetUsermailAddress();
        if (emailAddress == null)
        {
            return string.Empty;
        }
        return await SendEmail(emailAddress, _govNotifyOptions.Templates.ConfirmContactDeleted, personalisation);
    }
}
