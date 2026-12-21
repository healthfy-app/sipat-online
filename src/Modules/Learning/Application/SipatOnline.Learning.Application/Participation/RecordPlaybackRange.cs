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

        // the evidence is checked inside the save's transaction: the stretch it accepts and the progress are written with
        // one commit, and a save that fails afterwards does not leave the stretch counted in the session alone
        async Task<DomainError?> VerifyEvidenceAsync(CancellationToken token)
        {
            var evidenceResult = await playbackEvidenceVerifier.VerifyRangeAsync(
                command.SessionId,
                found.Value.Participant.Id,
                command.LessonId,
                command.StartMilliseconds,
                command.EndMilliseconds,
                token);
            if (!evidenceResult.IsSuccess)
            {
                return evidenceResult.Error;
            }

            return evidenceResult.Value ? null : LearningErrors.EvidenceInvalid;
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
            cancellationToken,
            VerifyEvidenceAsync);
    }
}
