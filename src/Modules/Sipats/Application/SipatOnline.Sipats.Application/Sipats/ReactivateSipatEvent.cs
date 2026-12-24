using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>A cancelled training comes back as a draft, with its days, to be published again.</summary>
public sealed class ReactivateSipatEvent(ManagedSipatEvents trainings) : IUseCase<ReactivateSipatEventCommand, SipatEvent>
{
    public Task<Result<SipatEvent>> HandleAsync(ReactivateSipatEventCommand command, CancellationToken cancellationToken) =>
        trainings.ChangeAsync(command.SipatEventId, SipatAuditActions.Reactivated, training => training.Reactivate(), cancellationToken);
}
