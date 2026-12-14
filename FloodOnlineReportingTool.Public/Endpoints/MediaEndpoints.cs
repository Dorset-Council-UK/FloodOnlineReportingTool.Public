using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Public.Authentication;
using FloodOnlineReportingTool.Public.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Security.Claims;

namespace FloodOnlineReportingTool.Public.Endpoints;

internal static class MediaEndpoints
{
    internal static async Task<Results<FileStreamHttpResult, NotFound, UnauthorizedHttpResult>> GetMedia(
        Guid floodReportSourceId,
        string blobName,
        ClaimsPrincipal user,
        IFloodReportSourceRepository floodReportSourceRepository,
        IMediaItemRepository mediaItemRepository,
        IAuthorizationService authorizationService,
        IBlobStorageService blobStorageService,
        CancellationToken cancellationToken)
    {
        var userId = user.UserId;
        if (userId is null)
        {
            return TypedResults.Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(blobName))
        {
            return TypedResults.NotFound();
        }

        var decodedBlobName = Uri.UnescapeDataString(blobName);
        var floodReportSourceExists = await floodReportSourceRepository.Exists(userId, floodReportSourceId, cancellationToken);
        if (!floodReportSourceExists)
        {
            if (!(await authorizationService.AuthorizeAsync(user, PolicyNames.Admin)).Succeeded)
            {
                return TypedResults.NotFound();
            }

            var mediaItems = await mediaItemRepository.GetByReport(floodReportSourceId, cancellationToken);
            if (!mediaItems.Any(item => string.Equals(item.BlobName, decodedBlobName, StringComparison.Ordinal) ||
                string.Equals($"{item.BlobName}.thumbnail.jpg", decodedBlobName, StringComparison.Ordinal)))
            {
                return TypedResults.NotFound();
            }
        }

        var result = await blobStorageService.OpenReadAsync(decodedBlobName, cancellationToken);
        if (result is null)
        {
            return TypedResults.NotFound();
        }

        // enableRangeProcessing allows video seeking
        return TypedResults.Stream(result.Value.Content, result.Value.ContentType, enableRangeProcessing: true);
    }
}
