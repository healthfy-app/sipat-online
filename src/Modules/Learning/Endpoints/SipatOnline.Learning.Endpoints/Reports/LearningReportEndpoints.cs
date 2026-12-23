using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Reports;

namespace SipatOnline.Learning.Endpoints.Reports;

/// <summary>What the company's administration reads of its people's days: the days, who did what, and one person's report.</summary>
public static class LearningReportEndpoints
{
    public static IEndpointRouteBuilder MapLearningReportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var reports = endpoints.MapGroup("/api/admin/learning")
            .WithTags("Learning reports")
            .RequireAuthorization("ManageUnits");

        reports.MapGet("/tracks", async (
                IUseCase<CompanyTracksQuery, IReadOnlyList<LearningTrackSummary>> listTracks, CancellationToken cancellationToken) =>
            (await listTracks.HandleAsync(new CompanyTracksQuery(), cancellationToken)).ToHttp(tracks => Results.Ok(tracks)))
            .RequireAuthorization("ManageCompany")
            .WithName("ListTenantLearningTracks");

        reports.MapGet("/participation", async (
                Guid? unitId,
                bool? unplaced,
                IUseCase<ParticipationQuery, IReadOnlyList<LearningParticipantProgress>> listParticipation,
                CancellationToken cancellationToken) =>
            (await listParticipation.HandleAsync(new ParticipationQuery(PeopleScope.Asked(unitId, unplaced)), cancellationToken))
                .ToHttp(people => Results.Ok(people)))
            .WithName("ListLearningParticipation");

        reports.MapGet("/participants/{participantId:guid}/report", async (
                Guid participantId,
                IUseCase<ParticipantReportQuery, LearningParticipantReport> getReport,
                CancellationToken cancellationToken) =>
            (await getReport.HandleAsync(new ParticipantReportQuery(participantId), cancellationToken)).ToHttp(report => Results.Ok(report)))
            .WithName("GetLearningParticipantReport");

        return endpoints;
    }
}
