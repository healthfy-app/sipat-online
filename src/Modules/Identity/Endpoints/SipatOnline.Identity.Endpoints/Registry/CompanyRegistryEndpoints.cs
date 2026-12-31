using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Endpoints.Registry;

/// <summary>The units and sectors of a company, and the sectors inside each unit.</summary>
public static class CompanyRegistryEndpoints
{
    public static IEndpointRouteBuilder MapCompanyRegistryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/registry").WithTags("Company registry");
        group.MapGet("/", async (IUseCase<GetCompanyRegistryQuery, CompanyRegistry> get, CancellationToken cancellationToken) =>
                (await get.HandleAsync(new GetCompanyRegistryQuery(), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .RequireAuthorization("ManageUnits").WithName("GetCompanyRegistry");
        // who is behind each number of the lists
        group.MapGet("/people", async (Guid? unitId, bool? unplaced, Guid? sectorId, [AsParameters] ListRequest list, IUseCase<ListRegistryPeopleQuery, Page<RegistryPerson>> find, CancellationToken cancellationToken) =>
                (await find.HandleAsync(new ListRegistryPeopleQuery(PeopleScope.Asked(unitId, unplaced), sectorId, list.Asked()), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .RequireAuthorization("ManageUnits").WithName("ListRegistryPeople");
        foreach (var (kind, plural, single) in new[] { (RegistryKind.Unit, "units", "Unit"), (RegistryKind.Sector, "sectors", "Sector") })
        {
            group.MapPost($"/{plural}", async (AddRegistryItemsRequest request, IUseCase<AddRegistryItemsCommand, CompanyRegistry> add, CancellationToken cancellationToken) =>
                    (await add.HandleAsync(new AddRegistryItemsCommand(kind, request.Names ?? []), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
                .RequireAuthorization("ManageCompany").WithName($"AddCompany{single}s");
            group.MapPut($"/{plural}/{{id:guid}}", async (Guid id, UpdateRegistryItemRequest request, IUseCase<UpdateRegistryItemCommand, RegistryItem> update, CancellationToken cancellationToken) =>
                    (await update.HandleAsync(new UpdateRegistryItemCommand(kind, id, request.Name, request.IsActive), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
                .RequireAuthorization("ManageCompany").WithName($"UpdateCompany{single}");
            group.MapDelete($"/{plural}/{{id:guid}}", async (Guid id, IUseCase<RemoveRegistryItemCommand, RegistryRemoval> remove, CancellationToken cancellationToken) =>
                    (await remove.HandleAsync(new RemoveRegistryItemCommand(kind, id), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
                .RequireAuthorization("ManageCompany").WithName($"RemoveCompany{single}");
        }

        group.MapPost("/units/{id:guid}/sectors", async (Guid id, AddRegistryItemsRequest request, IUseCase<AddUnitSectorsCommand, CompanyRegistry> add, CancellationToken cancellationToken) =>
                (await add.HandleAsync(new AddUnitSectorsCommand(id, request.Names), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .RequireAuthorization("ManageUnits").WithName("AddUnitSectors");
        group.MapDelete("/units/{id:guid}/sectors/{sectorId:guid}", async (Guid id, Guid sectorId, IUseCase<RemoveUnitSectorCommand, CompanyRegistry> remove, CancellationToken cancellationToken) =>
                (await remove.HandleAsync(new RemoveUnitSectorCommand(id, sectorId), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .RequireAuthorization("ManageUnits").WithName("RemoveUnitSector");
        return endpoints;
    }
}
