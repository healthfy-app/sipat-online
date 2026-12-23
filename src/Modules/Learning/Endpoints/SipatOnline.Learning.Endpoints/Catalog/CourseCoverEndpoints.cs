using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Endpoints.Shared;

namespace SipatOnline.Learning.Endpoints.Catalog;

/// <summary>The picture of a training of the catalog.</summary>
public static class CourseCoverEndpoints
{
    public static IEndpointRouteBuilder MapCourseCoverEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var catalog = endpoints.MapGroup("/api/platform/catalog")
            .WithTags("Platform course catalog")
            .RequireAuthorization("ManagePlatform");

        catalog.MapPut("/courses/{courseId:guid}/cover", (
            Guid courseId, HttpContext context, IUseCase<SetCourseCoverCommand, PlatformCourse> set, CancellationToken cancellationToken) =>
            context.TakeCoverAsync("Selecione uma foto para o curso.",
                file => set.HandleAsync(new SetCourseCoverCommand(courseId, file), cancellationToken), cancellationToken))
            .AcceptsPictureForm()
            .WithName("SetPlatformCourseCover");

        catalog.MapDelete("/courses/{courseId:guid}/cover", async (
            Guid courseId, IUseCase<RemoveCourseCoverCommand, PlatformCourse> remove, CancellationToken cancellationToken) =>
            (await remove.HandleAsync(new RemoveCourseCoverCommand(courseId), cancellationToken)).ToHttp(PlatformCourseResponse.Ok))
            .WithName("RemovePlatformCourseCover");

        catalog.MapGet("/courses/{courseId:guid}/cover", async (
            Guid courseId, string? v, HttpContext context, IUseCase<GetCourseCoverQuery, PlatformCourseCover> get,
            CancellationToken cancellationToken) =>
            (await get.HandleAsync(new GetCourseCoverQuery(courseId), cancellationToken))
                .ToHttp(cover => VersionedPicture.File(context, v, cover.Data, cover.ContentType)))
            .WithName("GetPlatformCourseCover");

        return endpoints;
    }
}
