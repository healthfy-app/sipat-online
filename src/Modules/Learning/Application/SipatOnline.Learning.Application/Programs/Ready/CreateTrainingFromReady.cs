using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs.Ready;

/// <summary>
/// A training of the operation taken ready: a new training for the whole company, with the days, the cover and the
/// publication of the one taken, all in one transaction. A step that is refused leaves nothing behind, not even the
/// training just created.
/// </summary>
public sealed class CreateTrainingFromReady(
    IUseCase<DatedReadyTrainingQuery, ReadyTraining> date,
    INewTrainings trainings,
    IUseCase<TakeReadyTrainingCommand, ProgramApplication> take,
    IApplicationUnitOfWork unitOfWork) : IUseCase<CreateTrainingFromReadyCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(CreateTrainingFromReadyCommand command, CancellationToken cancellationToken)
    {
        var ready = await date.HandleAsync(new DatedReadyTrainingQuery(command.CourseId, command.StartsOn, command.WeekdaysOnly), cancellationToken);
        if (!ready.IsSuccess) return ready.Error;

        // one whose days were taken out meanwhile is no longer there to take
        if (TrainingPeriod.Of(ready.Value.Days) is not { } period) return ProgramErrors.ReadyGone;

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        // one taken ready is the whole company's
        var created = await trainings.CreateForWholeCompanyAsync(ready.Value.Title, period.StartsAt, period.EndsAt, cancellationToken);
        if (!created.IsSuccess) return created;

        var taken = await take.HandleAsync(new TakeReadyTrainingCommand(created.Value, ready.Value, command.EndsOn, command.OpensByDay), cancellationToken);
        if (!taken.IsSuccess) return taken.Error;

        await transaction.CommitAsync(cancellationToken);
        return created;
    }
}
