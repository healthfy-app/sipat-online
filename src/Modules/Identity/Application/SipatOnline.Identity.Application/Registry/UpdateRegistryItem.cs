using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>Renames a unit or a sector, or puts it away and back. A change that changes nothing saves and writes nothing.</summary>
public sealed class UpdateRegistryItem(RegistryAccess access, IRegistryStore store, RegistryHistory history, IRegistryQueries queries)
    : IUseCase<UpdateRegistryItemCommand, RegistryItem>
{
    public async Task<Result<RegistryItem>> HandleAsync(UpdateRegistryItemCommand command, CancellationToken cancellationToken)
    {
        var caller = await access.CompanyAsync(cancellationToken);
        if (!caller.IsSuccess) return Result<RegistryItem>.Failure(caller.Error);
        var tenant = caller.Value.Tenant;

        var newName = command.Name is null ? null : RegistryErrors.Normalize(command.Name);
        if (newName is not null && (newName.Length == 0 || newName.Length > RegistryErrors.MaximumNameLength)) return Result<RegistryItem>.Failure(RegistryErrors.NameInvalid);
        var newKey = newName is null ? null : ProfileText.CatalogKey(newName);
        var item = await store.FindAsync(tenant, command.Kind, command.Id, cancellationToken);
        if (item is null) return Result<RegistryItem>.Failure(RegistryErrors.NotFound);
        if (newKey is not null && await store.NameTakenAsync(tenant, command.Kind, newKey, command.Id, cancellationToken)) return Result<RegistryItem>.Failure(RegistryErrors.Duplicate);

        var changed = item with { Name = newName ?? item.Name, NameKey = newKey ?? item.NameKey, IsActive = command.IsActive ?? item.IsActive };
        if (changed != item)
        {
            store.Put(tenant, command.Kind, changed, default);
            await history.WriteAsync(command.Kind == RegistryKind.Unit ? "identity.registry.unit_updated" : "identity.registry.sector_updated", command.Kind,
                command.Id.ToString("D"), cancellationToken);
            // neither the item nor its history stays
            if (!await store.SaveAsync(cancellationToken)) return Result<RegistryItem>.Failure(RegistryErrors.Duplicate);
        }

        return Result<RegistryItem>.Success(new RegistryItem(changed.Id, changed.Name, changed.IsActive,
            await queries.PeopleInAsync(tenant, command.Kind, command.Id, cancellationToken)));
    }
}
