using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>
/// Makes sectors inside a unit. A name the company already has (in another unit, or put away) is that same sector,
/// brought into this unit; a new name is a new sector of the company.
/// </summary>
public sealed class AddUnitSectors(RegistryAccess access, IRegistryStore store, IUnitSectorStore links, RegistryHistory history, IRegistryQueries queries, TimeProvider clock)
    : IUseCase<AddUnitSectorsCommand, CompanyRegistry>
{
    public async Task<Result<CompanyRegistry>> HandleAsync(AddUnitSectorsCommand command, CancellationToken cancellationToken)
    {
        var caller = await access.UnitAsync(command.UnitId, cancellationToken);
        if (!caller.IsSuccess) return Result<CompanyRegistry>.Failure(caller.Error);
        var (tenant, reach) = caller.Value;
        if (!await links.UnitExistsAsync(tenant, command.UnitId, cancellationToken)) return Result<CompanyRegistry>.Failure(RegistryErrors.NotFound);

        var sectors = (await store.AllAsync(tenant, RegistryKind.Sector, cancellationToken)).ToList();
        var linked = await links.SectorsOfAsync(command.UnitId, cancellationToken);
        var now = clock.GetUtcNow();
        var changed = false;
        foreach (var raw in command.Names ?? [])
        {
            var name = RegistryErrors.Normalize(raw);
            if (name.Length == 0) continue;
            if (name.Length > RegistryErrors.MaximumNameLength) return Result<CompanyRegistry>.Failure(RegistryErrors.NameInvalid);
            var key = ProfileText.CatalogKey(name);
            var index = sectors.FindIndex(item => item.NameKey == key);
            if (index < 0)
            {
                sectors.Add(new RegistryEntry(Guid.NewGuid(), name, key, true));
                index = sectors.Count - 1;
                store.Put(tenant, RegistryKind.Sector, sectors[index], now);
                changed = true;
            }
            else if (!sectors[index].IsActive)
            {
                // a name put away is put away for every unit: it is not a unit's to bring back
                if (!reach.WholeCompany) return Result<CompanyRegistry>.Failure(RegistryErrors.SectorInactive(sectors[index].Name));
                sectors[index] = sectors[index] with { IsActive = true };
                store.Put(tenant, RegistryKind.Sector, sectors[index], now);
                changed = true;
            }

            if (!linked.Add(sectors[index].Id)) continue;
            links.Link(tenant, command.UnitId, sectors[index].Id);
            changed = true;
        }

        if (changed)
        {
            await history.WriteAsync("identity.registry.unit_sector_added", RegistryKind.Unit, command.UnitId.ToString("D"), cancellationToken);
            // someone added the same name at the same time; nothing was saved, the caller can try again
            if (!await store.SaveAsync(cancellationToken)) return Result<CompanyRegistry>.Failure(RegistryErrors.Duplicate);
        }

        return Result<CompanyRegistry>.Success(await queries.LoadAsync(tenant, reach, cancellationToken));
    }
}
