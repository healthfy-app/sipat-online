using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// Gives a training just created the days it was taken ready with, and their cover, and publishes it: whoever takes
/// one ready does not change it, so there is nothing to do to it in between. Whether its days open each on its own
/// date is theirs to say; not said, it is as the operation made it.
/// </summary>
public sealed class TakeReadyTraining(
    ProgramSaving saving,
    IProgramTrainings trainings,
    IProgramContents contents,
    IProgramDays programDays,
    ProgramLaunching launching) : IUseCase<TakeReadyTrainingCommand, ProgramApplication>
{
    public async Task<Result<ProgramApplication>> HandleAsync(TakeReadyTrainingCommand command, CancellationToken cancellationToken)
    {
        var saved = await saving.SaveAsync(command.SipatId, command.Ready.Days, command.EndsOn, keepLimit: false,
            command.OpensByDay ?? command.Ready.OpensByDay, cancellationToken);
        if (!saved.IsSuccess) return Result<ProgramApplication>.Failure(saved.Error);
        var courseId = await trainings.CourseOfAsync(command.SipatId, cancellationToken);
        await contents.CopyCoverAsync(command.Ready.CourseId, courseId, cancellationToken);
        await programDays.SaveAsync(cancellationToken);
        return await launching.LaunchAsync(command.SipatId, cancellationToken);
    }
}
