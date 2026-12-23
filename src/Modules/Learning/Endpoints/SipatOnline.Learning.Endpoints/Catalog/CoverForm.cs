using Microsoft.AspNetCore.Http;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Endpoints.Shared;

namespace SipatOnline.Learning.Endpoints.Catalog;

/// <summary>The form the picture of a training comes in, in the field "cover".</summary>
internal static class CoverForm
{
    /// <param name="missing">What to say when no picture was sent.</param>
    /// <param name="keep">
    /// Keeps the picture, and gives the training back. It is asked even with no picture: who may not change the training is told that first.
    /// </param>
    public static async Task<IResult> TakeCoverAsync(
        this HttpContext context, string missing, Func<CoverFile?, Task<Result<PlatformCourse>>> keep, CancellationToken cancellationToken)
    {
        var file = await context.FindFileAsync("cover", cancellationToken);
        await using var content = file?.OpenReadStream();
        var kept = await keep(content is null ? null : new CoverFile(content, file!.ContentType, file.Length));
        return !kept.IsSuccess && kept.Error == CatalogErrors.CoverMissing
            ? Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: missing)
            : kept.ToHttp(PlatformCourseResponse.Ok);
    }
}
