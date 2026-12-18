using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>
/// The video a participant asks for, in the order of the checks: theirs, of a training that has not ended (when the
/// company has a term), of a day already open, and not an extra (an extra is only listed, it does not play here nor
/// record progress).
/// </summary>
public sealed class AssignedLessons(LearningActor actor, ILearningStore learningStore, TrainingWindow window, TimeProvider timeProvider)
{
    public async Task<Result<AssignedLesson>> FindAsync(Guid trackId, Guid lessonId, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess)
        {
            return Result<AssignedLesson>.Failure(participant.Error);
        }

        var lesson = await learningStore.FindAssignedLessonAsync(
            participant.Value.Tenant,
            participant.Value.Id,
            trackId,
            lessonId,
            cancellationToken);
        if (lesson is null)
        {
            return Result<AssignedLesson>.Failure(LearningErrors.LessonNotFound);
        }

        if (lesson.EndsAt is { } endsAt && await window.RefuseUseAsync(endsAt, cancellationToken) is { } ended)
        {
            return Result<AssignedLesson>.Failure(ended);
        }

        if (DayOpening.Refusal(lesson.OpensOn, timeProvider) is { } closed)
        {
            return Result<AssignedLesson>.Failure(closed);
        }

        return lesson.IsBonus
            ? Result<AssignedLesson>.Failure(BonusLesson.Refused)
            : Result<AssignedLesson>.Success(new AssignedLesson(participant.Value, lesson));
    }
}
