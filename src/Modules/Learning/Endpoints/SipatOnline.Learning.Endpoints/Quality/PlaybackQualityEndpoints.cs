using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Application.Quality.Viewers;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Endpoints.Quality;

/// <summary>How the videos play: the participant's browser tells it, and the operation reads one company or all side by side.</summary>
public static class PlaybackQualityEndpoints
{
    public static IEndpointRouteBuilder MapPlaybackQualityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/learning/tracks/{trackId:guid}/playback-quality", async (
                Guid trackId,
                PlaybackQualityRequest request,
                IUseCase<RecordPlaybackQualityCommand, Done> record,
                CancellationToken cancellationToken) =>
            (await request.OfDay(trackId).BindAsync(command => record.HandleAsync(command, cancellationToken))).ToHttp(_ => TypedResults.NoContent()))
            .WithTags("Learning")
            .RequireAuthorization("ParticipateInLearning")
            .WhenCompanyCloses(StillAnswers.NoOne)
            .WithName("RecordPlaybackQuality");

        endpoints.MapGroup("/api/platform").WithTags("Playback quality").RequireAuthorization("ManagePlatform").MapOneCompany().MapSideBySide();
        return endpoints;
    }

    private static RouteGroupBuilder MapOneCompany(this RouteGroupBuilder operation)
    {
        operation.MapGet("/companies/{companyId:guid}/playback-quality", async (
                Guid companyId,
                Guid? sipatId,
                int? day,
                IUseCase<CompanyPlaybackQualityQuery, CompanyPlaybackQuality> getQuality,
                CancellationToken cancellationToken) =>
            (await getQuality.HandleAsync(new CompanyPlaybackQualityQuery(companyId, sipatId, day), cancellationToken))
                .ToHttp(quality => TypedResults.Ok(quality)))
            .WithName("GetCompanyPlaybackQuality");

        // by: connection | device | quality | day | delivery | hour | video, and `of` which of them; trouble: stalled | neverStarted
        operation.MapGet("/companies/{companyId:guid}/playback-quality/people", async (
                Guid companyId,
                Guid? sipatId,
                int? day,
                string? by,
                string? of,
                string? trouble,
                [AsParameters] ListRequest list,
                IUseCase<QualityViewersQuery, Page<QualityViewer>> viewers,
                CancellationToken cancellationToken) =>
            (await viewers.HandleAsync(new QualityViewersQuery(companyId, sipatId, day,
                    new SessionCut(Choice.Of<SessionTrait>(by), of, Choice.Of<PlaybackTrouble>(trouble)), list.Asked()), cancellationToken))
                .ToHttp(page => TypedResults.Ok(page)))
            .WithName("ListQualityViewers");

        operation.MapGet("/companies/{companyId:guid}/playback-quality/summary.pdf", async (
                Guid companyId,
                Guid? sipatId,
                int? day,
                IUseCase<PlaybackQualitySummaryQuery, PlaybackQualitySummary> getSummary,
                CancellationToken cancellationToken) =>
            (await getSummary.HandleAsync(new PlaybackQualitySummaryQuery(companyId, sipatId, day), cancellationToken))
                .ToHttp(summary => TypedResults.File(summary.Pdf, "application/pdf", summary.FileName)))
            .HandsOver("application/pdf")
            .WithName("GetCompanyPlaybackQualitySummary");
        return operation;
    }

    private static void MapSideBySide(this RouteGroupBuilder operation) =>
        operation.MapGet("/playback-quality", async (
                DateOnly? from,
                DateOnly? to,
                IUseCase<PlaybackQualityComparisonQuery, CompanyQualityComparison> compare,
                CancellationToken cancellationToken) =>
            (await compare.HandleAsync(new PlaybackQualityComparisonQuery(from, to), cancellationToken))
                .ToHttp(comparison => TypedResults.Ok(comparison)))
            .WithName("ComparePlaybackQuality");
}
