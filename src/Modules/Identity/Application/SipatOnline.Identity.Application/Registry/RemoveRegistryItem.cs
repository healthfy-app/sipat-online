using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>
/// Takes a unit or sector off the company's list. One nobody has and no training is for is deleted; one in use is only
/// put away: it stops being offered, and the people and trainings that have it keep it.
/// </summary>
public sealed class RemoveRegistryItem(RegistryAccess access, IRegistryStore store, RegistryHistory history) : IUseCase<RemoveRegistryItemCommand, RegistryRemoval>
{
    public async Task<Result<RegistryRemoval>> HandleAsync(RemoveRegistryItemCommand command, CancellationToken cancellationToken)
    {
        var caller = await access.CompanyAsync(cancellationToken);
        if (!caller.IsSuccess) return Result<RegistryRemoval>.Failure(caller.Error);
        var tenant = caller.Value.Tenant;
        var (kind, id) = (command.Kind, command.Id);

        var item = await store.FindAsync(tenant, kind, id, cancellationToken);
        if (item is null) return Result<RegistryRemoval>.Failure(RegistryErrors.NotFound);
        var inUse = await store.InUseAsync(tenant, kind, id, cancellationToken);
        if (inUse) store.Put(tenant, kind, item with { IsActive = false }, default);
        else
        {
            store.Remove(kind, id);
            foreach (var coordinator in kind == RegistryKind.Unit ? await store.CoordinatorsOfAsync(tenant, id, cancellationToken) : [])
                await history.CoordinationEndedAsync(coordinator, id, cancellationToken);
        }

        await history.WriteAsync(kind == RegistryKind.Unit ? "identity.registry.unit_removed" : "identity.registry.sector_removed", kind, id.ToString("D"), cancellationToken);
        return await store.SaveAsync(cancellationToken)
            ? Result<RegistryRemoval>.Success(new RegistryRemoval(!inUse))
            : Result<RegistryRemoval>.Failure(RegistryErrors.Duplicate);
    }
}
