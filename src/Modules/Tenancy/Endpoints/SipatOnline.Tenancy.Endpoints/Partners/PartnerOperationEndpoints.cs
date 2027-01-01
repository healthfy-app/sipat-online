using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Application.Partners.Managers;

namespace SipatOnline.Tenancy.Endpoints.Partners;

/// <summary>
/// The operation's partners: the list, a new one with its first manager, more managers, and which companies are whose.
/// A partner is turned off and on like a company (PUT /api/platform/companies/{id}/status).
/// </summary>
public static class PartnerOperationEndpoints
{
    public static IEndpointRouteBuilder MapPartnerOperationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var platform = endpoints.MapGroup("/api/platform").WithTags("Partners").RequireAuthorization("ManagePlatform");

        platform.MapGet("/partners", async (IUseCase<ListPartnersQuery, IReadOnlyList<PartnerOverview>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListPartnersQuery(), cancellationToken)).ToHttp(partners => TypedResults.Ok(partners)));

        platform.MapPost("/partners", async (CreatePartnerRequest request, IUseCase<CreatePartnerCommand, Guid> create,
                CancellationToken cancellationToken) =>
            (await create.HandleAsync(new CreatePartnerCommand(request.Key, request.Name, request.Cnpj, request.Manager?.Login,
                    request.Manager?.Name, request.Manager?.Password), cancellationToken))
                .ToHttp(id => TypedResults.Created($"/api/platform/partners/{id:D}", new IdAnswer(id))));

        platform.MapGet("/partners/{partnerId:guid}/managers", async (Guid partnerId,
                IUseCase<ListPartnerManagersQuery, IReadOnlyList<PartnerManagerContact>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListPartnerManagersQuery(partnerId), cancellationToken)).ToHttp(managers => TypedResults.Ok(managers)));

        platform.MapPost("/partners/{partnerId:guid}/managers", async (Guid partnerId, PartnerManagerRequest request,
                IUseCase<AddPartnerManagerCommand, Guid> add, CancellationToken cancellationToken) =>
            (await add.HandleAsync(new AddPartnerManagerCommand(partnerId, request.Login, request.Name, request.Password), cancellationToken))
                .ToHttp(id => TypedResults.Created($"/api/platform/partners/{partnerId:D}/managers/{id:D}", new IdAnswer(id))));

        platform.MapPut("/companies/{companyId:guid}/partner", async (Guid companyId, CompanyPartnerRequest request,
                IUseCase<LinkCompanyToPartnerCommand, Done> link, CancellationToken cancellationToken) =>
            (await link.HandleAsync(new LinkCompanyToPartnerCommand(companyId, request.PartnerId), cancellationToken))
                .ToHttp(_ => TypedResults.NoContent()));

        platform.MapDelete("/companies/{companyId:guid}/partner", async (Guid companyId,
                IUseCase<LinkCompanyToPartnerCommand, Done> link, CancellationToken cancellationToken) =>
            (await link.HandleAsync(new LinkCompanyToPartnerCommand(companyId, null), cancellationToken)).ToHttp(_ => TypedResults.NoContent()));
        return endpoints;
    }
}
