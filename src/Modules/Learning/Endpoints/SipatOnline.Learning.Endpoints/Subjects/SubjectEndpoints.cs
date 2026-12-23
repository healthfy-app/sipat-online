using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Subjects;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Endpoints.Videos;

namespace SipatOnline.Learning.Endpoints.Subjects;

/// <summary>
/// The assuntos: how the library is classified, like genres, from a list the operation keeps. A video can be in several,
/// and they only help to find it.
/// </summary>
public static class SubjectEndpoints
{
    public static IEndpointRouteBuilder MapSubjectEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var catalog = endpoints.MapGroup("/api/platform/catalog")
            .WithTags("Platform course catalog")
            .RequireAuthorization("ManagePlatform");

        catalog.MapGet("/subjects", async (IUseCase<ListSubjectsQuery, IReadOnlyList<VideoSubject>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListSubjectsQuery(), cancellationToken))
                .ToHttp(subjects => Results.Ok(subjects.Select(VideoSubjectResponse.From).ToArray())))
            .WithName("ListSubjects");

        catalog.MapPost("/subjects", async (
            CreateSubjectRequest request, IUseCase<CreateSubjectCommand, KeptSubject> create, CancellationToken cancellationToken) =>
            (await create.HandleAsync(new CreateSubjectCommand(request.Name), cancellationToken)).ToHttp(Kept))
            .WithName("CreateSubject");

        catalog.MapDelete("/subjects/{subjectId:guid}", async (
            Guid subjectId, IUseCase<DeleteSubjectCommand, Done> delete, CancellationToken cancellationToken) =>
            (await delete.HandleAsync(new DeleteSubjectCommand(subjectId), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .WithName("DeleteSubject");

        catalog.MapGet("/video-subjects", async (
            IUseCase<ListVideoSubjectsQuery, IReadOnlyList<VideoSubjects>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListVideoSubjectsQuery(), cancellationToken))
                .ToHttp(videos => Results.Ok(videos.Select(VideoSubjectsResponse.From).ToArray())))
            .WithName("ListVideoSubjects");

        catalog.MapPut("/videos/{videoId:guid}/subjects", async (
            Guid videoId, SetVideoSubjectsRequest request, IUseCase<SetVideoSubjectsCommand, VideoSubjects> set, CancellationToken cancellationToken) =>
            (await set.HandleAsync(new SetVideoSubjectsCommand(videoId, request.SubjectIds), cancellationToken))
                .ToHttp(video => Results.Ok(VideoSubjectsResponse.From(video))))
            .WithName("SetVideoSubjects");

        catalog.MapPut("/videos/subjects", async (
            BulkVideoChangeRequest request, IUseCase<ChangeVideosSubjectsCommand, Done> change, CancellationToken cancellationToken) =>
            (await change.HandleAsync(new ChangeVideosSubjectsCommand(request.ToChange()), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .WithName("ChangeVideosSubjects");

        return endpoints;
    }

    private static IResult Kept(KeptSubject kept)
    {
        var subject = VideoSubjectResponse.From(kept.Subject);
        return kept.IsNew ? Results.Created($"/api/platform/catalog/subjects/{subject.Id}", subject) : Results.Ok(subject);
    }
}
