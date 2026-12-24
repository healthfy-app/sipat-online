using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>The name, the description and the dates of a training change; who it is for changes on its own screen.</summary>
public sealed class UpdateSipatEvent(ManagedSipatEvents trainings) : IUseCase<UpdateSipatEventCommand, SipatEvent>
{
    public Task<Result<SipatEvent>> HandleAsync(UpdateSipatEventCommand command, CancellationToken cancellationToken)
    {
        var data = command.Data;
        return trainings.ChangeAsync(command.SipatEventId, SipatAuditActions.Updated,
            training => training.Update(data.Title, data.Description, data.StartsAt, data.EndsAt), cancellationToken);
    }
}
