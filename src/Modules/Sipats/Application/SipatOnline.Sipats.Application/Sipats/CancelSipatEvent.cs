using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>A training is called off: it stays in the history and can come back as a draft.</summary>
public sealed class CancelSipatEvent(ManagedSipatEvents trainings) : IUseCase<CancelSipatEventCommand, SipatEvent>
{
    public Task<Result<SipatEvent>> HandleAsync(CancelSipatEventCommand command, CancellationToken cancellationToken) =>
        trainings.ChangeAsync(command.SipatEventId, SipatAuditActions.Cancelled, training => training.Cancel(), cancellationToken);
}
