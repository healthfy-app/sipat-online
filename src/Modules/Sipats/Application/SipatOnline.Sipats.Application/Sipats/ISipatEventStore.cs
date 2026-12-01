using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

public interface ISipatEventStore
{
    /// <summary>Adds the training with who it is for, to be saved together. A failure adds nothing.</summary>
    Task<Result<bool>> AddAsync(SipatEvent sipatEvent, SipatEventAudience audience, CancellationToken cancellationToken);

    /// <summary>The training, when whoever asks sees it.</summary>
    Task<SipatEvent?> FindAsync(TenantId tenantId, Guid id, CancellationToken cancellationToken);

    /// <summary>Whether it is theirs to change; only of one they see.</summary>
    Task<Result<bool>> CheckOwnedAsync(TenantId tenantId, Guid id, CancellationToken cancellationToken);

    /// <summary>The trainings whoever asks sees.</summary>

    Task<SipatEventPage> ListAsync(
        TenantId tenantId,
        int offset,
        int limit,
        CancellationToken cancellationToken);

    Task SaveAsync(SipatEvent sipatEvent, CancellationToken cancellationToken);
}
