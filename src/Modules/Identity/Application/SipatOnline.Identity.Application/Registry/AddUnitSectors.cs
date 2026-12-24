using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>
/// Makes sectors inside a unit. A name the company already has (in another unit, or put away) is that same sector,
/// brought into this unit; a new name is a new sector of the company.
/// </summary>
public sealed class AddUnitSectors(
    RegistryAccess access,
    IRegistryStore store,
    IUnitSectorStore links,
    IRegistryQueries queries,
    AuditedChange audited,
    AuditLines lines) : IUseCase<AddUnitSectorsCommand, CompanyRegistry>
{
    public async Task<Result<CompanyRegistry>> HandleAsync(AddUnitSectorsCommand command, CancellationToken cancellationToken)
    {
        var caller = await access.UnitAsync(command.UnitId, cancellationToken);
        if (!caller.IsSuccess) return caller.Error;
        var (tenant, reach) = caller.Value;
        var names = RegistryNames.Read(command.Names);
        if (!names.IsSuccess) return names.Error;
        if (!await links.UnitExistsAsync(tenant, command.UnitId, cancellationToken)) return RegistryErrors.NotFound;

        var sectors = await store.AllAsync(tenant, RegistryKind.Sector, cancellationToken);
        var plan = Plan(names.Value, sectors, await links.SectorsOfAsync(tenant, command.UnitId, cancellationToken));
        // a name put away is put away for every unit: it is not a unit's to bring back
        if (!reach.WholeCompany && plan.Back is [var away, ..]) return RegistryErrors.SectorInactive(away.Name);

        if (!plan.IsEmpty)
        {
            var saved = await audited.RunAsync(
                token => SaveAsync(tenant, command.UnitId, plan, token),
                _ => lines.UnitSectors(tenant, RegistryAuditActions.UnitSectorAdded, command.UnitId),
                cancellationToken);
            if (!saved.IsSuccess) return saved.Error;
        }

        return Result<CompanyRegistry>.Success(await queries.LoadAsync(tenant, reach, cancellationToken));
    }

    private static Additions Plan(IReadOnlyList<RegistryName> names, IReadOnlyList<RegistryEntry> sectors, ISet<Guid> linked)
    {
        var known = sectors.ToDictionary(sector => sector.NameKey, StringComparer.Ordinal);
        var asked = names.Select(name => known.GetValueOrDefault(name.Key) ?? RegistryEntry.New(name)).ToArray();
        return new Additions(
            asked.Where(sector => !known.ContainsKey(sector.NameKey)).ToArray(),
            asked.Where(sector => !sector.IsActive).ToArray(),
            asked.Select(sector => sector.Id).Where(id => !linked.Contains(id)).ToArray());
    }

    private async Task<Result<Done>> SaveAsync(TenantId tenant, Guid unitId, Additions plan, CancellationToken cancellationToken)
    {
        // someone added the same name at the same time: nothing is saved, and the caller can try again
        if (plan.New.Count > 0 && !await store.AddAsync(tenant, RegistryKind.Sector, plan.New, cancellationToken)) return RegistryErrors.Duplicate;
        var back = plan.Back.Select(sector => sector with { IsActive = true }).ToArray();
        if (back.Length > 0 && !await store.UpdateAsync(tenant, RegistryKind.Sector, back, cancellationToken)) return RegistryErrors.Duplicate;
        if (plan.Linked.Count > 0) await links.LinkAsync(tenant, unitId, plan.Linked, cancellationToken);
        return Done.Success;
    }

    /// <summary>What a list of names means for the unit: the sectors to make, the ones to bring back and the ones to put in it.</summary>
    private sealed record Additions(IReadOnlyList<RegistryEntry> New, IReadOnlyList<RegistryEntry> Back, IReadOnlyList<Guid> Linked)
    {
        public bool IsEmpty => New.Count + Back.Count + Linked.Count == 0;
    }
}
