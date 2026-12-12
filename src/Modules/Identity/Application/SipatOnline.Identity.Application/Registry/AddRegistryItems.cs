using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>Adds units or sectors; a name the company already has is skipped.</summary>
public sealed class AddRegistryItems(RegistryAccess access, IRegistryStore store, RegistryHistory history, IRegistryQueries queries, TimeProvider clock)
    : IUseCase<AddRegistryItemsCommand, CompanyRegistry>
{
    public async Task<Result<CompanyRegistry>> HandleAsync(AddRegistryItemsCommand command, CancellationToken cancellationToken)
    {
        var caller = await access.CompanyAsync(cancellationToken);
        if (!caller.IsSuccess) return Result<CompanyRegistry>.Failure(caller.Error);
        var (tenant, reach) = caller.Value;

        var wanted = new List<(string Name, string Key)>();
        foreach (var raw in command.Names ?? [])
        {
            var name = RegistryErrors.Normalize(raw);
            if (name.Length == 0) continue;
            if (name.Length > RegistryErrors.MaximumNameLength) return Result<CompanyRegistry>.Failure(RegistryErrors.NameInvalid);
            wanted.Add((name, ProfileText.CatalogKey(name)));
        }

        var now = clock.GetUtcNow();
        var existing = (await store.AllAsync(tenant, command.Kind, cancellationToken)).Select(item => item.NameKey).ToHashSet();
        var added = 0;
        foreach (var (name, key) in wanted)
        {
            if (!existing.Add(key)) continue;
            store.Put(tenant, command.Kind, new RegistryEntry(Guid.NewGuid(), name, key, true), now);
            added++;
        }

        if (added > 0)
        {
            await history.WriteAsync(command.Kind == RegistryKind.Unit ? "identity.registry.unit_added" : "identity.registry.sector_added", command.Kind,
                tenant.ToString("D"), cancellationToken);
            // someone pasted the same name at the same time; nothing was saved, the caller can try again
            if (!await store.SaveAsync(cancellationToken)) return Result<CompanyRegistry>.Failure(RegistryErrors.Duplicate);
        }

        return Result<CompanyRegistry>.Success(await queries.LoadAsync(tenant, reach, cancellationToken));
    }
}
