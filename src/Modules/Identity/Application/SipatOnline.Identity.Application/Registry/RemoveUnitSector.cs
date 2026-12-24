using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>
/// Takes a sector out of a unit. It stays in the company's list and in the other units. While someone of the unit is in
/// it, it cannot leave: those people would be in a sector their unit does not have.
/// </summary>
public sealed class RemoveUnitSector(
    RegistryAccess access,
    IUnitSectorStore links,
    IRegistryQueries queries,
    AuditedChange audited,
    AuditLines lines) : IUseCase<RemoveUnitSectorCommand, CompanyRegistry>
{
    public async Task<Result<CompanyRegistry>> HandleAsync(RemoveUnitSectorCommand command, CancellationToken cancellationToken)
    {
        var caller = await access.UnitAsync(command.UnitId, cancellationToken);
        if (!caller.IsSuccess) return caller.Error;
        var (tenant, reach) = caller.Value;
        var removed = await audited.RunAsync(
            token => RemoveAsync(tenant, command.UnitId, command.SectorId, token),
            _ => lines.UnitSectors(tenant, RegistryAuditActions.UnitSectorRemoved, command.UnitId),
            cancellationToken);
        if (!removed.IsSuccess) return removed.Error;
        return Result<CompanyRegistry>.Success(await queries.LoadAsync(tenant, reach, cancellationToken));
    }

    private async Task<Result<Done>> RemoveAsync(TenantId tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken)
    {
        if (!(await links.SectorsOfAsync(tenant, unitId, cancellationToken)).Contains(sectorId)) return RegistryErrors.NotFound;
        if (await links.PeopleInAsync(tenant, unitId, sectorId, cancellationToken) is > 0 and var people) return RegistryErrors.UnitSectorInUse(people);
        await links.UnlinkAsync(tenant, unitId, sectorId, cancellationToken);
        return Done.Success;
    }
}
