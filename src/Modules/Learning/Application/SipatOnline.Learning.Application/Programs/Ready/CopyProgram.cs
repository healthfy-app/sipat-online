using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs.Ready;

/// <summary>
/// Starts the training from the days of another one (same company): new days, same videos and games, dates left to
/// the new start date. The copy is the same training with new dates: how its days open, its cover, the games in the
/// middle of its videos and the ones its plan hides come along, all in one transaction: a step that fails leaves the
/// training as it was.
/// </summary>
public sealed class CopyProgram(
    ProgramReading reading,
    ProgramSaving saving,
    IProgramTrainings trainings,
    IProgramContents contents,
    ITrainingCheckpoints checkpoints,
    IApplicationUnitOfWork unitOfWork) : IUseCase<CopyProgramCommand, IReadOnlyList<ProgramDay>>
{
    public async Task<Result<IReadOnlyList<ProgramDay>>> HandleAsync(CopyProgramCommand command, CancellationToken cancellationToken)
    {
        var source = await reading.KeptAsync(command.SourceId, cancellationToken);
        if (!source.IsSuccess) return source;
        if (source.Value.Count == 0) return Result<IReadOnlyList<ProgramDay>>.Failure(ProgramErrors.EmptyToCopy);
        var copy = source.Value.Select(day => day with { Id = Guid.NewGuid(), Date = null }).ToArray();
        if (await trainings.CourseOfAsync(command.SourceId, cancellationToken) is not { } from) return Result<IReadOnlyList<ProgramDay>>.Failure(ProgramErrors.NotFound);
        var opensByDay = (await contents.ScheduleAsync(from, cancellationToken)).OpensByDay;
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var saved = await saving.SaveCopyAsync(command.SipatId, copy, endsOn: null, keepLimit: true, opensByDay, cancellationToken);
        if (!saved.IsSuccess) return saved;

        if (await trainings.CourseOfAsync(command.SipatId, cancellationToken) is not { } to) return Result<IReadOnlyList<ProgramDay>>.Failure(ProgramErrors.NotFound);
        // in place of the ones the models gave them, even for a video that has none there
        var stops = await checkpoints.InAsync(from, cancellationToken);
        await checkpoints.SetAsync(to, saved.Value.SelectMany(day => day.VideoIds).Distinct()
            .ToDictionary(id => id, id => stops.GetValueOrDefault(id) ?? []), cancellationToken);
        await contents.CopyCoverAsync(from, to, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return saved;
    }
}
