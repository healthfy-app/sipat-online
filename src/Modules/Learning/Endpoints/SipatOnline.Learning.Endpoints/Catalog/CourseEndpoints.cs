using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Catalog;

/// <summary>The trainings of the catalog, as the operation makes them in Conteúdo: what they are and what they hold.</summary>
public static class CourseEndpoints
{
    public static IEndpointRouteBuilder MapCourseEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var catalog = endpoints.MapGroup("/api/platform/catalog")
            .WithTags("Platform course catalog")
            .RequireAuthorization("ManagePlatform");

        catalog.MapGet("/courses", async (
            IUseCase<ListCoursesQuery, IReadOnlyList<PlatformCourse>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListCoursesQuery(), cancellationToken))
                .ToHttp(courses => Results.Ok(courses.Select(PlatformCourseResponse.From).ToArray())))
            .WithName("ListPlatformCourses");

        catalog.MapPost("/courses", async (
            CreatePlatformCourseRequest request, IUseCase<CreateCourseCommand, PlatformCourse> create, CancellationToken cancellationToken) =>
            (await create.HandleAsync(new CreateCourseCommand(request.Title, request.Description, request.GamificationEnabled), cancellationToken))
                .ToHttp(Created))
            .WithName("CreatePlatformCourse");

        catalog.MapPut("/courses/{courseId:guid}", async (
            Guid courseId, UpdatePlatformCourseRequest request, IUseCase<UpdateCourseDetailsCommand, PlatformCourse> update,
            CancellationToken cancellationToken) =>
            (await update.HandleAsync(request.ToCommand(courseId), cancellationToken)).ToHttp(PlatformCourseResponse.Ok))
            .WithName("UpdatePlatformCourse");

        catalog.MapDelete("/courses/{courseId:guid}", async (
            Guid courseId, IUseCase<DeleteCourseCommand, Done> delete, CancellationToken cancellationToken) =>
            (await delete.HandleAsync(new DeleteCourseCommand(courseId), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .WithName("DeletePlatformCourse");

        // the week copies of the SIPATs (trainings opened from a company's planner): Conteúdo hides them, the editor says whose week it is
        catalog.MapGet("/sipat-weeks", async (
            IUseCase<SipatWeeksQuery, IReadOnlyList<SipatWeekInfo>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new SipatWeeksQuery(), cancellationToken)).ToHttp(weeks => Results.Ok(weeks)))
            .WithName("ListSipatWeeks");

        catalog.MapPut("/courses/{courseId:guid}/ready-sipat", async (
            Guid courseId, SetReadySipatRequest request, IUseCase<OfferReadySipatCommand, Done> offer, CancellationToken cancellationToken) =>
            (await offer.HandleAsync(new OfferReadySipatCommand(courseId, request.Ready), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .WithName("SetPlatformCourseReadySipat");

        catalog.MapPost("/courses/{courseId:guid}/duplicate", async (
            Guid courseId, IUseCase<DuplicateCourseCommand, PlatformCourse> duplicate, CancellationToken cancellationToken) =>
            (await duplicate.HandleAsync(new DuplicateCourseCommand(courseId), cancellationToken)).ToHttp(Created))
            .WithName("DuplicatePlatformCourse");

        catalog.MapPut("/courses/{courseId:guid}/videos", async (
            Guid courseId, SetPlatformCourseVideosRequest request, IUseCase<SetCourseVideosCommand, PlatformCourse> set,
            CancellationToken cancellationToken) =>
            (await set.HandleAsync(new SetCourseVideosCommand(courseId, request.VideoIds), cancellationToken)).ToHttp(PlatformCourseResponse.Ok))
            .WithName("SetPlatformCourseVideos");

        catalog.MapPut("/courses/{courseId:guid}/structure", async (
            Guid courseId, SetPlatformCourseStructureRequest request, IUseCase<SetCourseStructureCommand, PlatformCourse> set,
            CancellationToken cancellationToken) =>
            (await set.HandleAsync(new SetCourseStructureCommand(courseId, request.ToLessons()), cancellationToken)).ToHttp(PlatformCourseResponse.Ok))
            .WithName("SetPlatformCourseStructure");

        return endpoints;
    }

    private static IResult Created(PlatformCourse course) =>
        Results.Created($"/api/platform/catalog/courses/{course.Id:D}", PlatformCourseResponse.From(course));
}
