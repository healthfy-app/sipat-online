using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>
/// Applies one save to the participant's progress for the video, creating it on the first save.
/// When two saves create it at the same moment (two tabs, a resend), the later one is applied on
/// top of the row the other created, instead of failing.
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
        CancellationToken cancellationToken)
    {
        var (participant, lesson) = (found.Participant, found.Lesson);
        var now = timeProvider.GetUtcNow();
        var progress = await learningStore.FindProgressAsync(participant.Tenant, participant.Id, lesson.LessonId, cancellationToken);
        var isNew = progress is null;
        if (progress is null)
        {
            var startResult = LearningProgress.Start(
                participant.Tenant,
                participant.Id,
                trackId,
                lesson.RevisionId,
                lesson.LessonId,
                lesson.DurationMilliseconds,
                options.CompletionThresholdPercent,
                now);
            if (!startResult.IsSuccess)
            {
                return startResult;
            }

            progress = startResult.Value;
        }
        else if (progress.TrackId != trackId || progress.RevisionId != lesson.RevisionId)
        {
            return Result<LearningProgress>.Failure(LearningErrors.RevisionMismatch);
        }

        var result = apply(progress, now);
        if (!result.IsSuccess)
        {
            return result;
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!isNew)
        {
            await learningStore.SaveProgressAsync(progress, cancellationToken);
        }
        else if (!await learningStore.TryAddProgressAsync(progress, cancellationToken))
        {
            var existing = await learningStore.FindProgressAsync(participant.Tenant, participant.Id, lesson.LessonId, cancellationToken);
            if (existing is null || existing.TrackId != trackId || existing.RevisionId != lesson.RevisionId)
            {
                return Result<LearningProgress>.Failure(LearningErrors.RevisionMismatch);
            }

            // the other save may have stamped a later time than ours: this one happens now
            result = apply(existing, timeProvider.GetUtcNow());
            if (!result.IsSuccess)
            {
                return result;
            }

            await learningStore.SaveProgressAsync(existing, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
