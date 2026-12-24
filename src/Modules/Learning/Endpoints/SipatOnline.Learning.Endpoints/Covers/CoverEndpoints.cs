using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Application.Covers;

namespace SipatOnline.Learning.Endpoints.Covers;

/// <summary>
/// The pictures of a participant's trainings. Their addresses carry a version (a new picture comes with a new one), so the
/// browser keeps them and the covers do not travel again on every visit.
/// </summary>
public static class CoverEndpoints
{
    public static IEndpointRouteBuilder MapCoverEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var day = endpoints.MapGroup("/api/learning/tracks/{trackId:guid}")
            .RequireAuthorization("ParticipateInLearning")
            .WithTags("Learning activities")
            .WhenCompanyCloses(StillAnswers.NoOne);

        day.MapGet("/cover", async (
                Guid trackId,
                string? v,
                HttpContext context,
                IUseCase<DayCoverQuery, PlatformCourseCover> getCover,
                CancellationToken cancellationToken) =>
            (await getCover.HandleAsync(new DayCoverQuery(trackId), cancellationToken)).ToHttp(cover =>
            {
                // asked without the version, it is kept for an hour
                context.Response.Headers.CacheControl = string.IsNullOrEmpty(v) ? "private, max-age=3600" : VersionedFile.KeptForGood;
                return new LightPicture(cover.Data, cover.ContentType, LightPicture.CoverWidth);
            }));

        day.MapGet("/training-cover", async (
                Guid trackId,
                string? v,
                HttpContext context,
                IUseCase<TrainingCoverQuery, PlatformCourseCover> getCover,
                CancellationToken cancellationToken) =>
            (await getCover.HandleAsync(new TrainingCoverQuery(trackId), cancellationToken))
                .ToHttp(cover => VersionedPicture.File(context, v, cover.Data, cover.ContentType)));

        return endpoints;
    }
}
