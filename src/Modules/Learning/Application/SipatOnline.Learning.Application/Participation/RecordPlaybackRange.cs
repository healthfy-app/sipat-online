using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>Counts a stretch of a video as watched, when the playback session says it can be true.</summary>
public sealed class RecordPlaybackRange(AssignedLessons lessons, IPlaybackEvidenceVerifier evidence, ProgressSaving saving)
    : IUseCase<RecordPlaybackRangeCommand, LearningProgress>
{
    public async Task<Result<LearningProgress>> HandleAsync(RecordPlaybackRangeCommand command, CancellationToken cancellationToken)
    {
        var found = await lessons.FindAsync(command.TrackId, command.LessonId, cancellationToken);
        if (!found.IsSuccess) return found.Error;

        // the evidence is checked inside the save's transaction: the stretch it accepts and the progress are written with
        // one commit, and a save that fails afterwards does not leave the stretch counted in the session alone
        async Task<DomainError?> VerifyEvidenceAsync(CancellationToken token) =>
            await evidence.VerifyRangeAsync(command.SessionId, found.Value.Participant.Id, command.LessonId,
                command.StartMilliseconds, command.EndMilliseconds, token)
                ? null
                : LearningErrors.EvidenceInvalid;

        return await saving.ApplyAsync(
            command.TrackId,
            found.Value,
            (progress, at) =>
            {
                var range = progress.RecordVerifiedRange(command.StartMilliseconds, command.EndMilliseconds, at);
                if (!range.IsSuccess) return range;

                var position = progress.SavePlaybackPosition(command.PositionMilliseconds, at);
                return position.IsSuccess ? range : position;
            },
            cancellationToken,
            VerifyEvidenceAsync);
    }
}
