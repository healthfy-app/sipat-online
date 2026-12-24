using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>A draft training goes out to the people it is for.</summary>
public sealed class PublishSipatEvent(ManagedSipatEvents trainings) : IUseCase<PublishSipatEventCommand, SipatEvent>
{
    public Task<Result<SipatEvent>> HandleAsync(PublishSipatEventCommand command, CancellationToken cancellationToken) =>
        trainings.ChangeAsync(command.SipatEventId, SipatAuditActions.Published, training => training.Publish(), cancellationToken);
}
