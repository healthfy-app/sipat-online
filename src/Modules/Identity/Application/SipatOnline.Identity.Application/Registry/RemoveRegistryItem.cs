using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>
/// Takes a unit or sector off the company's list. One nobody has and no training is for is deleted; one in use is only
/// put away: it stops being offered, and the people and trainings that have it keep it.
/// </summary>
public sealed class RemoveRegistryItem(
    RegistryAccess access,
    ICompanyPeopleStore people,
    IRegistryStore store,
    ICoordinationStore coordination,
    AuditedChange audited,
    AuditLines lines) : IUseCase<RemoveRegistryItemCommand, RegistryRemoval>
{
    public async Task<Result<RegistryRemoval>> HandleAsync(RemoveRegistryItemCommand command, CancellationToken cancellationToken)
    {
        var caller = await access.CompanyAsync(cancellationToken);
        if (!caller.IsSuccess) return caller.Error;
        var tenant = caller.Value.Tenant;
        var removed = await audited.RunAsync(
            token => RemoveAsync(tenant, command.Kind, command.Id, token),
            // whoever coordinated a unit that is gone does not any more, and the history says it
            removal => [.. lines.Coordination(tenant, [], removal.Uncoordinated), lines.RegistryRemoved(tenant, command.Kind, command.Id)],
            cancellationToken);
        return removed.Map(removal => new RegistryRemoval(removal.Deleted));
    }

    private async Task<Result<Removal>> RemoveAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken)
    {
        // nobody is given the unit to coordinate while it goes
        await people.LockCompanyAsync(tenant, cancellationToken);
        if (await store.FindAsync(tenant, kind, id, cancellationToken) is not { } item) return RegistryErrors.NotFound;
        if (await store.InUseAsync(tenant, kind, id, cancellationToken))
            return await store.UpdateAsync(tenant, kind, [item with { IsActive = false }], cancellationToken)
                ? Result<Removal>.Success(new Removal(Deleted: false, []))
                : RegistryErrors.Duplicate;

        var uncoordinated = kind == RegistryKind.Unit ? await coordination.OfUnitAsync(tenant, id, cancellationToken) : [];
        await store.RemoveAsync(tenant, kind, id, cancellationToken);
        return Result<Removal>.Success(new Removal(Deleted: true, uncoordinated));
    }

    private sealed record Removal(bool Deleted, IReadOnlyCollection<CoordinationLink> Uncoordinated);
}
