using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>The units and sectors of a company. Each change finds what it changes by itself, and is saved in the transaction of whoever asks.</summary>
public interface IRegistryStore
{
    /// <summary>All the units, or all the sectors, of the company.</summary>
    Task<IReadOnlyList<RegistryEntry>> AllAsync(TenantId tenant, RegistryKind kind, CancellationToken cancellationToken);

    Task<RegistryEntry?> FindAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken);

    Task<bool> NameTakenAsync(TenantId tenant, RegistryKind kind, string nameKey, Guid exceptId, CancellationToken cancellationToken);

    /// <summary>
    /// Whether someone of the company, or a training, has it; or who is still to come in: a line of the HR list nobody used
    /// yet, a link of the signup, someone waiting to be let in.
    /// </summary>
    Task<bool> InUseAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken);

    /// <summary>False when someone saved one of the names at the same moment; then none of them stays.</summary>
    Task<bool> AddAsync(TenantId tenant, RegistryKind kind, IReadOnlyCollection<RegistryEntry> entries, CancellationToken cancellationToken);

    /// <summary>The names and the states of items of the list. False when someone saved one of the names at the same moment.</summary>
    Task<bool> UpdateAsync(TenantId tenant, RegistryKind kind, IReadOnlyCollection<RegistryEntry> entries, CancellationToken cancellationToken);

    /// <summary>Deletes an item nobody has, with which units had it and who coordinated it.</summary>
    Task RemoveAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken);
}
