using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>
/// Applies one save to the participant's progress for the video, creating it on the first save. The row is read and held
/// inside the transaction: two saves of the same video (the 25% mark crossing the save on leaving, two tabs, a resend)
/// take turns, and the second merges on top of what the first wrote instead of writing over it with what it read before.
/// When two saves create the row at the same moment, the later one is applied on top of the row the other created.
/// A check that writes too (the evidence of a watched stretch) runs first inside the same transaction: what it accepts
/// and the progress are kept or undone together, with a single commit.
/// </summary>
public sealed class ProgressSaving(
    ILearningStore learningStore,
    IApplicationUnitOfWork unitOfWork,
    LearningProgressOptions options,
    TimeProvider timeProvider)
{
    public async Task<Result<LearningProgress>> ApplyAsync(
        Guid trackId,
        AssignedLesson found,
        Func<LearningProgress, DateTimeOffset, Result<LearningProgress>> apply,
        CancellationToken cancellationToken,
        Func<CancellationToken, Task<DomainError?>>? check = null)
    {
        var (participant, lesson) = (found.Participant, found.Lesson);
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (check is not null && await check(cancellationToken) is { } refused)
        {
            return Result<LearningProgress>.Failure(refused);
        }

        var progress = await learningStore.FindProgressAsync(participant.Tenant, participant.Id, lesson.LessonId, cancellationToken, holdRow: true);
        // read after the row is ours: a save that waited for another one happens after it
        var now = timeProvider.GetUtcNow();
        Result<LearningProgress> result;
        if (progress is not null)
        {
            if (progress.TrackId != trackId || progress.RevisionId != lesson.RevisionId) return Result<LearningProgress>.Failure(LearningErrors.RevisionMismatch);
            result = apply(progress, now);
            if (!result.IsSuccess) return result;
            await learningStore.SaveProgressAsync(progress, cancellationToken);
        }
        else
        {
            var startResult = LearningProgress.Start(participant.Tenant, participant.Id, trackId, lesson.RevisionId, lesson.LessonId,
                lesson.DurationMilliseconds, options.CompletionThresholdPercent, now);
            if (!startResult.IsSuccess) return startResult;

            result = apply(startResult.Value, now);
            if (!result.IsSuccess) return result;
            if (!await learningStore.TryAddProgressAsync(startResult.Value, cancellationToken))
            {
                var existing = await learningStore.FindProgressAsync(participant.Tenant, participant.Id, lesson.LessonId, cancellationToken, holdRow: true);
                if (existing is null || existing.TrackId != trackId || existing.RevisionId != lesson.RevisionId)
                {
                    return Result<LearningProgress>.Failure(LearningErrors.RevisionMismatch);
                }

                // the other save may have stamped a later time than ours: this one happens now
                result = apply(existing, timeProvider.GetUtcNow());
                if (!result.IsSuccess) return result;
                await learningStore.SaveProgressAsync(existing, cancellationToken);
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
