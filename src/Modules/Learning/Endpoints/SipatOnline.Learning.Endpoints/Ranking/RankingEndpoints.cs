using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Ranking;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Endpoints.Ranking;

/// <summary>The games ranking: what a participant sees of it, and the whole of it for the company.</summary>
public static class RankingEndpoints
{
    public static IEndpointRouteBuilder MapRankingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // by: people | sector | unit; scope: all | unit | sector (the participant's own); period: all | week | today;
        // top: how many of the first ones are shown (the participant opens more by tapping the dots)
        endpoints.MapGet("/api/learning/ranking", async (
            string? by, string? scope, string? period, int? top, IUseCase<GetRankingQuery, ParticipantRanking> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new GetRankingQuery(new RankingAsked(by, scope, period, top)), cancellationToken)).ToHttp(RankingAnswer.Of))
            .RequireAuthorization()
            .WithTags("Game ranking");

        var company = endpoints.MapGroup("/api/admin/learning/ranking")
            .RequirePlan(PlanFeature.Games)
            .RequireAuthorization("ManageCompany")
            .WithTags("Game ranking");

        company.MapGet("/as-participant", async (
            string? by, string? scope, string? period, int? top, IUseCase<PreviewRankingQuery, ParticipantRanking> preview, CancellationToken cancellationToken) =>
            (await preview.HandleAsync(new PreviewRankingQuery(new RankingAsked(by, scope, period, top)), cancellationToken)).ToHttp(RankingAnswer.Of));

        // the people come a page at a time (skip, take) and can be searched by name (q)
        company.MapGet("", async (
            Guid? unitId, bool? unplaced, Guid? sectorId, string? period, string? q, int? skip, int? take, string? sort, bool? descending,
            IUseCase<GetCompanyRankingQuery, CompanyRanking> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new GetCompanyRankingQuery(PeopleScope.Asked(unitId, unplaced), sectorId, period, q, skip, take, sort, descending), cancellationToken))
                .ToHttp(ranking => TypedResults.Ok(ranking)));

        // who a number of the page counts (who: players | pointless; without it, everyone)
        company.MapGet("/people", async (
            Guid? unitId, bool? unplaced, Guid? sectorId, string? period, string? who, [AsParameters] ListRequest list,
            IUseCase<ListRankingPeopleQuery, Page<CountedPerson>> people, CancellationToken cancellationToken) =>
            (await people.HandleAsync(new ListRankingPeopleQuery(PeopleScope.Asked(unitId, unplaced), sectorId, period, who, list.Asked()), cancellationToken))
                .ToHttp(page => TypedResults.Ok(page)));

        company.MapGet("/settings", async (IUseCase<GetRankingSettingsQuery, RankingSettings> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new GetRankingSettingsQuery(), cancellationToken)).ToHttp(settings => TypedResults.Ok(settings)));

        company.MapPut("/settings", async (
            RankingSettings request, IUseCase<SaveRankingSettingsCommand, RankingSettings> save, CancellationToken cancellationToken) =>
            (await save.HandleAsync(new SaveRankingSettingsCommand(request), cancellationToken)).ToHttp(settings => TypedResults.Ok(settings)));

        return endpoints;
    }
}
