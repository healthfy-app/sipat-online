using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>Keeps where the person stopped in a video, to go on from there. It does not count as watched.</summary>
public sealed class SavePlaybackPosition(AssignedLessons lessons, ProgressSaving saving) : IUseCase<SavePlaybackPositionCommand, LearningProgress>
{
    public async Task<Result<LearningProgress>> HandleAsync(SavePlaybackPositionCommand command, CancellationToken cancellationToken)
    {
        var found = await lessons.FindAsync(command.TrackId, command.LessonId, cancellationToken);
        if (!found.IsSuccess) return found.Error;

        return await saving.ApplyAsync(command.TrackId, found.Value,
            (progress, at) => progress.SavePlaybackPosition(command.PositionMilliseconds, at), cancellationToken);
    }
}
