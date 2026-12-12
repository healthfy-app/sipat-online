using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Application.Participation;

public sealed class SavePlaybackPosition(AssignedLessons lessons, ProgressSaving saving)
    : IUseCase<SavePlaybackPositionCommand, LearningProgress>
{
    public async Task<Result<LearningProgress>> HandleAsync(SavePlaybackPositionCommand command, CancellationToken cancellationToken)
    {
        var found = await lessons.FindAsync(command.TrackId, command.LessonId, cancellationToken);
        if (!found.IsSuccess)
        {
            return Result<LearningProgress>.Failure(found.Error);
        }

        return await saving.ApplyAsync(
            command.TrackId,
            found.Value,
            (progress, at) => progress.SavePlaybackPosition(command.PositionMilliseconds, at),
            cancellationToken);
    }
}
