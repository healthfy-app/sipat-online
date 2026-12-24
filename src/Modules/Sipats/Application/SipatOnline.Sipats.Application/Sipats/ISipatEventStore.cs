using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>
/// The company's trainings. Reads see only the company of the request, through the company filter: the use cases check there
/// is one (<see cref="SipatEventAccess.Company"/>) before asking.
/// </summary>
public interface ISipatEventStore
{
    /// <summary>Adds the training with the groups it is for (decided by <see cref="SipatEventCreation"/>), to be saved together.</summary>
    Task AddAsync(SipatEvent sipatEvent, IReadOnlyList<SipatEventTarget> targets, CancellationToken cancellationToken);

    /// <summary>The training, when whoever asks sees it.</summary>
    Task<SipatEvent?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Nobody else changes the training until the transaction ends: it is read after this, and saved before that.</summary>
    Task HoldAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Whether it is theirs to change; only of one they see.</summary>
    Task<Result<Done>> CheckOwnedAsync(TenantId tenantId, Guid id, CancellationToken cancellationToken);

    /// <summary>The trainings whoever asks sees.</summary>
    Task<Page<SipatEvent>> ListAsync(PageRequest page, CancellationToken cancellationToken);

    /// <summary>Writes the training, held since it was read, in the transaction of who asks.</summary>
    Task SaveAsync(SipatEvent sipatEvent, CancellationToken cancellationToken);
}
