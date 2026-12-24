using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Application.CompanyTrainings;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Endpoints.Catalog;
using SipatOnline.Learning.Endpoints.Games;
using SipatOnline.Learning.Endpoints.Shared;
using SipatOnline.Learning.Endpoints.Videos;

namespace SipatOnline.Learning.Endpoints.CompanyTrainings;

/// <summary>
/// The video editor for a company's own training: the same editor the operation has in Conteúdo, opened to the company's
/// administrator inside what its plan allows, and to a coordinator in what is only of their units.
/// </summary>
public static class CompanyTrainingEndpoints
{
    public static IEndpointRouteBuilder MapCompanyTrainingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var editor = endpoints.MapGroup("/api/admin/training-editor")
            .WithTags("Training editor")
            .RequireAuthorization("ManageUnits");
        MapTraining(editor);
        MapCover(editor);
        MapGames(editor);
        return endpoints;
    }

    /// <summary>The training itself: opened, renamed, and its videos put in order.</summary>
    private static void MapTraining(RouteGroupBuilder editor)
    {
        editor.MapGet("/courses/{courseId:guid}", async (
            Guid courseId, IUseCase<CompanyTrainingQuery, CompanyTrainingContent> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new CompanyTrainingQuery(courseId), cancellationToken)).ToHttp(Opened))
            .WithName("GetTrainingEditorCourse");

        editor.MapGet("/sipats/{sipatId:guid}", async (
            Guid sipatId, IUseCase<CompanyTrainingOfSipatQuery, CompanyTrainingContent> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new CompanyTrainingOfSipatQuery(sipatId), cancellationToken)).ToHttp(Opened))
            .WithName("GetTrainingEditorBySipat");

        editor.MapPut("/courses/{courseId:guid}", async (
            Guid courseId, UpdatePlatformCourseRequest request, IUseCase<UpdateCompanyTrainingCommand, PlatformCourse> update,
            CancellationToken cancellationToken) =>
            (await update.HandleAsync(new UpdateCompanyTrainingCommand(courseId, request.Title, request.Description), cancellationToken))
                .ToHttp(PlatformCourseResponse.Ok))
            .WithName("UpdateTrainingEditorCourse");

        editor.MapPut("/courses/{courseId:guid}/structure", async (
            Guid courseId, SetPlatformCourseStructureRequest request, IUseCase<SetCompanyTrainingStructureCommand, PlatformCourse> set,
            CancellationToken cancellationToken) =>
            (await set.HandleAsync(new SetCompanyTrainingStructureCommand(courseId, request.ToLessons()), cancellationToken))
                .ToHttp(PlatformCourseResponse.Ok))
            .WithName("SetTrainingEditorStructure");
    }

    private static void MapCover(RouteGroupBuilder editor)
    {
        editor.MapPut("/courses/{courseId:guid}/cover", (
            Guid courseId, HttpContext context, IUseCase<SetCompanyTrainingCoverCommand, PlatformCourse> set, CancellationToken cancellationToken) =>
            context.TakeCoverAsync(file => set.HandleAsync(new SetCompanyTrainingCoverCommand(courseId, file), cancellationToken), cancellationToken))
            .AcceptsPictureForm()
            .WithName("SetTrainingEditorCover");

        editor.MapDelete("/courses/{courseId:guid}/cover", async (
            Guid courseId, IUseCase<RemoveCompanyTrainingCoverCommand, PlatformCourse> remove, CancellationToken cancellationToken) =>
            (await remove.HandleAsync(new RemoveCompanyTrainingCoverCommand(courseId), cancellationToken)).ToHttp(PlatformCourseResponse.Ok))
            .WithName("RemoveTrainingEditorCover");

        editor.MapGet("/courses/{courseId:guid}/cover", async (
            Guid courseId, string? v, HttpContext context, IUseCase<CompanyTrainingCoverQuery, PlatformCourseCover> get,
            CancellationToken cancellationToken) =>
            (await get.HandleAsync(new CompanyTrainingCoverQuery(courseId), cancellationToken))
                .ToHttp(cover => VersionedPicture.File(context, v, cover.Data, cover.ContentType)))
            .WithName("GetTrainingEditorCover");
    }

    /// <summary>The games between the videos and in the middle of them.</summary>
    private static void MapGames(RouteGroupBuilder editor)
    {
        editor.MapPut("/courses/{courseId:guid}/modules", async (
            Guid courseId, SetCourseModulesRequest request, IUseCase<PlaceCompanyTrainingGamesCommand, PlatformCourse> place,
            CancellationToken cancellationToken) =>
            (await place.HandleAsync(new PlaceCompanyTrainingGamesCommand(courseId, request.ToPlacements()), cancellationToken))
                .ToHttp(PlatformCourseResponse.Ok))
            .WithName("SetTrainingEditorModules");

        editor.MapPut("/courses/{courseId:guid}/videos/{videoId:guid}/checkpoints", async (
            Guid courseId, Guid videoId, SetVideoCheckpointsRequest request, IUseCase<PlaceCompanyTrainingCheckpointsCommand, PlatformCourseVideo> place,
            CancellationToken cancellationToken) =>
            (await place.HandleAsync(new PlaceCompanyTrainingCheckpointsCommand(courseId, videoId, request.ToCheckpoints()), cancellationToken))
                .ToHttp(video => TypedResults.Ok(PlatformCourseVideoResponse.From(video))))
            .WithName("SetTrainingEditorCheckpoints");
    }

    private static Ok<TrainingEditorResponse> Opened(CompanyTrainingContent training) => TypedResults.Ok(TrainingEditorResponse.From(training));
}
