using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>Renames a unit or a sector, or puts it away and back. A change that changes nothing saves and writes nothing.</summary>
public sealed class UpdateRegistryItem(
    RegistryAccess access,
    IRegistryStore store,
    IRegistryQueries queries,
    AuditedChange audited,
    AuditLines lines) : IUseCase<UpdateRegistryItemCommand, RegistryItem>
{
    public async Task<Result<RegistryItem>> HandleAsync(UpdateRegistryItemCommand command, CancellationToken cancellationToken)
    {
        var caller = await access.CompanyAsync(cancellationToken);
        if (!caller.IsSuccess) return caller.Error;
        var tenant = caller.Value.Tenant;
        var (kind, id) = (command.Kind, command.Id);
        var name = command.Name is null ? null : RegistryName.Create(command.Name);
        if (name is { IsSuccess: false }) return name.Error;

        if (await store.FindAsync(tenant, kind, id, cancellationToken) is not { } item) return RegistryErrors.NotFound;
        if (name is not null && await store.NameTakenAsync(tenant, kind, name.Value.Key, id, cancellationToken)) return RegistryErrors.Duplicate;

        var changed = item with { Name = name?.Value.Value ?? item.Name, NameKey = name?.Value.Key ?? item.NameKey, IsActive = command.IsActive ?? item.IsActive };
        if (changed != item)
        {
            var saved = await audited.RunAsync(
                // neither the item nor its history stays when someone took the name at the same time
                async token => await store.UpdateAsync(tenant, kind, [changed], token) ? Done.Success : RegistryErrors.Duplicate,
                _ => lines.RegistryUpdated(tenant, kind, id),
                cancellationToken);
            if (!saved.IsSuccess) return saved.Error;
        }

        return Result<RegistryItem>.Success(
            new RegistryItem(id, changed.Name, changed.IsActive, await queries.PeopleInAsync(tenant, kind, id, cancellationToken)));
    }
}
