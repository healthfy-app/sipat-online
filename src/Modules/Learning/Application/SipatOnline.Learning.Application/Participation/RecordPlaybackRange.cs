using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Application.Participation;

public sealed class RecordPlaybackRange(
    AssignedLessons lessons,
    IPlaybackEvidenceVerifier playbackEvidenceVerifier,
    ProgressSaving saving) : IUseCase<RecordPlaybackRangeCommand, LearningProgress>
{
    public async Task<Result<LearningProgress>> HandleAsync(RecordPlaybackRangeCommand command, CancellationToken cancellationToken)
    {
        var found = await lessons.FindAsync(command.TrackId, command.LessonId, cancellationToken);
        if (!found.IsSuccess)
        {
            return Result<LearningProgress>.Failure(found.Error);
        }

        var evidenceResult = await playbackEvidenceVerifier.VerifyRangeAsync(
            command.SessionId,
            found.Value.Participant.Id,
            command.LessonId,
            command.StartMilliseconds,
            command.EndMilliseconds,
            cancellationToken);
        if (!evidenceResult.IsSuccess)
        {
            return Result<LearningProgress>.Failure(evidenceResult.Error);
        }

        if (!evidenceResult.Value)
        {
            return Result<LearningProgress>.Failure(LearningErrors.EvidenceInvalid);
        }

        return await saving.ApplyAsync(
            command.TrackId,
            found.Value,
            (progress, at) =>
            {
                var rangeResult = progress.RecordVerifiedRange(command.StartMilliseconds, command.EndMilliseconds, at);
                if (!rangeResult.IsSuccess)
                {
                    return rangeResult;
                }

                var positionResult = progress.SavePlaybackPosition(command.PositionMilliseconds, at);
                return positionResult.IsSuccess ? rangeResult : positionResult;
            },
            cancellationToken);
    }
}
