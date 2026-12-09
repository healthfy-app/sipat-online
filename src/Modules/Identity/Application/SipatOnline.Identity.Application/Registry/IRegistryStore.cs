namespace SipatOnline.Identity.Application.Registry;

/// <summary>The units and sectors of a company, changed and saved. What is found here is kept until it is saved.</summary>
public interface IRegistryStore
{
    /// <summary>All the units, or all the sectors, of the company.</summary>
    Task<IReadOnlyList<RegistryEntry>> AllAsync(Guid tenant, RegistryKind kind, CancellationToken cancellationToken);

    Task<RegistryEntry?> FindAsync(Guid tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken);

    Task<bool> NameTakenAsync(Guid tenant, RegistryKind kind, string nameKey, Guid exceptId, CancellationToken cancellationToken);

    /// <summary>Whether someone of the company, or a training, has it.</summary>
    Task<bool> InUseAsync(Guid tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken);

    /// <summary>A new item, or what changed in one found, for the next save.</summary>
    void Put(Guid tenant, RegistryKind kind, RegistryEntry entry, DateTimeOffset now);

    /// <summary>Takes an item found away on the next save.</summary>
    void Remove(RegistryKind kind, Guid id);

    Task<IReadOnlyList<Guid>> CoordinatorsOfAsync(Guid tenant, Guid unitId, CancellationToken cancellationToken);

    /// <summary>False when someone saved the same name at the same moment; then nothing stays.</summary>
    Task<bool> SaveAsync(CancellationToken cancellationToken);
}
