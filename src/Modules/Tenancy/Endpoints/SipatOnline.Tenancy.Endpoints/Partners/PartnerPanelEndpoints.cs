using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Partners;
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
        endpoints.MapGet("/api/partner/panel", async (IUseCase<GetPartnerPanelQuery, PartnerPanel> panel, CancellationToken cancellationToken) =>
                (await panel.HandleAsync(new GetPartnerPanelQuery(), cancellationToken)).ToHttp(value => Results.Ok(value)))
            .RequireAuthorization("SeePartner");
        // its companies in one place, only to read: what is done about each is inside the company (its manager enters it)
        endpoints.MapGet("/api/partner/trainings", async (IUseCase<PartnerTrainingsQuery, IReadOnlyList<PartnerTrainingLine>> trainings, CancellationToken cancellationToken) =>
                (await trainings.HandleAsync(new PartnerTrainingsQuery(), cancellationToken)).ToHttp(value => Results.Ok(value)))
            .RequireAuthorization("SeePartner");
        endpoints.MapGet("/api/partner/people", async (Guid? companyId, string? q, int? page, int? size, IUseCase<PartnerPeopleQuery, PartnerPeoplePage> people,
                CancellationToken cancellationToken) =>
                (await people.HandleAsync(new PartnerPeopleQuery(companyId, q, page ?? 1, size ?? PartnerPeopleQuery.MaximumPageSize), cancellationToken)).ToHttp(value => Results.Ok(value)))
            .RequireAuthorization("SeePartner");

        endpoints.MapPut("/api/partner/identity", async (
                TenantAppearanceRequest request,
                ITenantContext tenant,
                IUseCase<ChangeCompanyAppearanceCommand, TenantBrandingResponse> changeAppearance,
                CancellationToken cancellationToken) =>
            {
                if (tenant.PartnerPortalId is null || tenant.CurrentTenantId != tenant.PartnerPortalId)
                    return Results.NotFound(new { title = PartnerErrors.PanelNotFound.Message });
                var result = await changeAppearance.HandleAsync(new ChangeCompanyAppearanceCommand(request.PrimaryColor, request.SecondaryColor,
                    request.LogoBase64, request.RemoveLogo, request.BannerBase64, request.RemoveBanner), cancellationToken);
                // the look of the partner's address: it stays the partner's portal, or the page takes it for a company's
                return result.ToHttp(branding => Results.Ok(branding with { PartnerPortal = true }));
            })
            .RequireAuthorization("ManagePartner")
            .WithMetadata(new RequestSizeLimitAttribute(TenantImageLimits.AppearanceRequestMaximumBytes));
        return endpoints;
    }
}
