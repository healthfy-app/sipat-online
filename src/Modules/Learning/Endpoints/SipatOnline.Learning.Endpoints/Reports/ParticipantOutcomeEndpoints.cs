using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Reports;

namespace SipatOnline.Learning.Endpoints.Reports;

/// <summary>What a person made of the games and the certificates they have: for their administration, and for the operation.</summary>
public static class ParticipantOutcomeEndpoints
{
    public static IEndpointRouteBuilder MapParticipantOutcomeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/admin/learning/participants/{participantId:guid}/outcomes", async (
                Guid participantId, IUseCase<ParticipantOutcomesQuery, ParticipantOutcomes> getOutcomes, CancellationToken cancellationToken) =>
            (await getOutcomes.HandleAsync(new ParticipantOutcomesQuery(participantId), cancellationToken))
                .ToHttp(outcomes => TypedResults.Ok(outcomes)))
            .WithTags("Learning reports")
            .RequireAuthorization("ManageUnits");

        endpoints.MapGet("/api/platform/companies/{companyId:guid}/learning/participants/{participantId:guid}/outcomes", async (
                Guid companyId,
                Guid participantId,
                IUseCase<CompanyParticipantOutcomesQuery, ParticipantOutcomes> getOutcomes,
                CancellationToken cancellationToken) =>
            (await getOutcomes.HandleAsync(new CompanyParticipantOutcomesQuery(companyId, participantId), cancellationToken))
                .ToHttp(outcomes => TypedResults.Ok(outcomes)))
            .WithTags("Learning reports")
            .RequireAuthorization("ManagePlatform");

        return endpoints;
    }
}
