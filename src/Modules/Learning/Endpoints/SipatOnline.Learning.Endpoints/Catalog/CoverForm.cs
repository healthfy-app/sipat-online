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
    /// <param name="keep">Keeps the picture, and gives the training back.</param>
    public static async Task<IResult> TakeCoverAsync(
        this HttpContext context, string missing, Func<CoverFile, Task<Result<PlatformCourse>>> keep, CancellationToken cancellationToken)
    {
        if (await context.FindFileAsync("cover", cancellationToken) is not { } file)
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: missing);
        await using var content = file.OpenReadStream();
        return (await keep(new CoverFile(content, file.ContentType, file.Length))).ToHttp(PlatformCourseResponse.Ok);
    }
}
