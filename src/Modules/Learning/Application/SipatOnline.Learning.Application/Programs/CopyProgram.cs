using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// Starts the training from the days of another one (same company): new days, same videos and games, dates left to
/// the new start date. The copy is the same training with new dates: how its days open, its cover and the games in
/// the middle of its videos come along.
/// </summary>
public sealed class CopyProgram(
    ProgramReading reading,
    ProgramSaving saving,
    IProgramTrainings trainings,
    IProgramContents contents,
    IProgramDays programDays) : IUseCase<CopyProgramCommand, IReadOnlyList<ProgramDay>>
{
    public async Task<Result<IReadOnlyList<ProgramDay>>> HandleAsync(CopyProgramCommand command, CancellationToken cancellationToken)
    {
        var source = await reading.GetAsync(command.SourceId, cancellationToken);
        if (!source.IsSuccess) return source;
        if (source.Value.Count == 0) return Result<IReadOnlyList<ProgramDay>>.Failure(ProgramErrors.EmptyToCopy);
        var copy = source.Value.Select(day => day with { Id = Guid.NewGuid(), Date = null }).ToArray();
        var from = await trainings.CourseOfAsync(command.SourceId, cancellationToken);
        var opensByDay = (await contents.ScheduleAsync(from, cancellationToken)).OpensByDay;
        var saved = await saving.SaveAsync(command.SipatId, copy, endsOn: null, keepLimit: true, opensByDay, cancellationToken);
        if (!saved.IsSuccess) return saved;

        var to = await trainings.CourseOfAsync(command.SipatId, cancellationToken);
        var kept = saved.Value.SelectMany(day => day.VideoIds).ToHashSet();
        await programDays.CopyCheckpointsAsync(from, to, kept, cancellationToken);
        await contents.CopyCoverAsync(from, to, cancellationToken);
        await programDays.SaveAsync(cancellationToken);
        return saved;
    }
}
