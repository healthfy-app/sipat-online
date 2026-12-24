using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>Adds units or sectors; a name the company already has is skipped.</summary>
public sealed class AddRegistryItems(
    RegistryAccess access,
    IRegistryStore store,
    IRegistryQueries queries,
    AuditedChange audited,
    AuditLines lines) : IUseCase<AddRegistryItemsCommand, CompanyRegistry>
{
    public async Task<Result<CompanyRegistry>> HandleAsync(AddRegistryItemsCommand command, CancellationToken cancellationToken)
    {
        var caller = await access.CompanyAsync(cancellationToken);
        if (!caller.IsSuccess) return caller.Error;
        var (tenant, reach) = caller.Value;
        var names = RegistryNames.Read(command.Names);
        if (!names.IsSuccess) return names.Error;

        var existing = (await store.AllAsync(tenant, command.Kind, cancellationToken)).Select(item => item.NameKey).ToHashSet(StringComparer.Ordinal);
        var added = names.Value.Where(name => !existing.Contains(name.Key)).Select(RegistryEntry.New).ToArray();
        if (added.Length > 0)
        {
            var saved = await audited.RunAsync(
                // someone pasted the same name at the same time: nothing is saved, and the caller can try again
                async token => await store.AddAsync(tenant, command.Kind, added, token) ? Done.Success : RegistryErrors.Duplicate,
                _ => lines.RegistryAdded(tenant, command.Kind),
                cancellationToken);
            if (!saved.IsSuccess) return saved.Error;
        }

        return Result<CompanyRegistry>.Success(await queries.LoadAsync(tenant, reach, cancellationToken));
    }
}
