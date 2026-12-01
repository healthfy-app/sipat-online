using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

public interface ISipatEventStore
{
    /// <summary>Adds the training with who it is for, to be saved together. A failure adds nothing.</summary>
    Task<Result<bool>> AddAsync(SipatEvent sipatEvent, SipatEventAudience audience, CancellationToken cancellationToken);

    Task<SipatEvent?> FindAsync(TenantId tenantId, Guid id, CancellationToken cancellationToken);

    Task<SipatEventPage> ListAsync(
        TenantId tenantId,
        int offset,
        int limit,
        CancellationToken cancellationToken);

    Task SaveAsync(SipatEvent sipatEvent, CancellationToken cancellationToken);
}
