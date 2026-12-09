using FluentValidation;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>The name, the description and the dates of a training change; who it is for changes on its own screen.</summary>
public sealed class UpdateSipatEvent(SipatEventAccess access, IValidator<SipatEventDataRequest> validator, ManagedSipatEvents trainings)
    : IUseCase<UpdateSipatEventCommand, SipatEvent>
{
    public async Task<Result<SipatEvent>> HandleAsync(UpdateSipatEventCommand command, CancellationToken cancellationToken)
    {
        var manages = await access.ManagesAsync(cancellationToken);
        if (!manages.IsSuccess) return Result<SipatEvent>.Failure(manages.Error);

        var data = command.Data;
        var validation = await validator.ValidateAsync(data, cancellationToken);
        if (!validation.IsValid) return Result<SipatEvent>.Failure(SipatsErrors.Invalid(validation));

        return await trainings.ChangeAsync(command.SipatEventId, "sipat.updated",
            training => training.Update(data.Title, data.Description, data.StartsAt, data.EndsAt), cancellationToken);
    }
}
