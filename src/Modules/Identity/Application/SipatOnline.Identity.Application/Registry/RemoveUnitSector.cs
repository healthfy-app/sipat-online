using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>
/// Takes a sector out of a unit. It stays in the company's list and in the other units. While someone of the unit is in
/// it, it cannot leave: those people would be in a sector their unit does not have.
/// </summary>
public sealed class RemoveUnitSector(RegistryAccess access, IRegistryStore store, IUnitSectorStore links, RegistryHistory history, IRegistryQueries queries)
    : IUseCase<RemoveUnitSectorCommand, CompanyRegistry>
{
    public async Task<Result<CompanyRegistry>> HandleAsync(RemoveUnitSectorCommand command, CancellationToken cancellationToken)
    {
        var caller = await access.UnitAsync(command.UnitId, cancellationToken);
        if (!caller.IsSuccess) return Result<CompanyRegistry>.Failure(caller.Error);
        var (tenant, reach) = caller.Value;
        var people = await links.PeopleInAsync(tenant, command.UnitId, command.SectorId, cancellationToken);
        if (!await links.UnlinkAsync(tenant, command.UnitId, command.SectorId, cancellationToken)) return Result<CompanyRegistry>.Failure(RegistryErrors.NotFound);
        if (people > 0) return Result<CompanyRegistry>.Failure(RegistryErrors.UnitSectorInUse(people));

        await history.WriteAsync("identity.registry.unit_sector_removed", RegistryKind.Unit, command.UnitId.ToString("D"), cancellationToken);
        await store.SaveAsync(cancellationToken);
        return Result<CompanyRegistry>.Success(await queries.LoadAsync(tenant, reach, cancellationToken));
    }
}
