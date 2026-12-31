using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Application.Partners.Trainings;
using SipatOnline.Tenancy.Domain.Appearance;
using SipatOnline.Tenancy.Endpoints.Appearance;

namespace SipatOnline.Tenancy.Endpoints.Partners;

/// <summary>
/// The partner's own address: its panel, seen by its managers and by the operation (which only reads), and its look,
/// changed only by its managers. Its look is read like any address's, at /api/tenant/branding.
/// </summary>
public static class PartnerPanelEndpoints
{
    public static IEndpointRouteBuilder MapPartnerPanelEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var partner = endpoints.MapGroup("/api/partner").WithTags("Partner panel");

        partner.MapGet("/panel", async (IUseCase<GetPartnerPanelQuery, PartnerPanel> panel, CancellationToken cancellationToken) =>
                (await panel.HandleAsync(new GetPartnerPanelQuery(), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .RequireAuthorization("SeePartner");
        // its companies in one place, only to read: what is done about each is inside the company (its manager enters it)
        partner.MapGet("/trainings", async (IUseCase<PartnerTrainingsQuery, IReadOnlyList<PartnerTrainingLine>> trainings, CancellationToken cancellationToken) =>
                (await trainings.HandleAsync(new PartnerTrainingsQuery(), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .RequireAuthorization("SeePartner");
        partner.MapGet("/trainings/{trainingId:guid}/people", async (Guid trainingId, bool? finished, [AsParameters] ListRequest list,
                IUseCase<PartnerTrainingPeopleQuery, Page<PartnerTrainingPerson>> people, CancellationToken cancellationToken) =>
                (await people.HandleAsync(new PartnerTrainingPeopleQuery(trainingId, finished ?? false, list.Asked()), cancellationToken)).ToHttp(page => TypedResults.Ok(page)))
            .RequireAuthorization("SeePartner");
        partner.MapGet("/people", async (Guid? companyId, string? q, int? page, int? size, string? sort, bool? descending, IUseCase<PartnerPeopleQuery, PartnerPeoplePage> people,
                CancellationToken cancellationToken) =>
                (await people.HandleAsync(new PartnerPeopleQuery(companyId, q, page ?? 1, size ?? PartnerPeopleQuery.MaximumPageSize, sort, descending), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .RequireAuthorization("SeePartner");

        partner.MapPut("/identity", async (
                TenantAppearanceRequest request,
                IUseCase<ChangePartnerAppearanceCommand, TenantBrandingResponse> changeAppearance,
                CancellationToken cancellationToken) =>
            (await changeAppearance.HandleAsync(new ChangePartnerAppearanceCommand(request.Command()), cancellationToken)).ToHttp(branding => TypedResults.Ok(branding)))
            .RequireAuthorization("ManagePartner")
            .WithMetadata(new RequestSizeLimitAttribute(TenantImageLimits.AppearanceRequestMaximumBytes));
        return endpoints;
    }
}
