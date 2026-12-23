using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>
/// The video a participant asks for, in the order of the checks: theirs, of a training that has not ended (when the
/// company has a term), of a day already open, and not an extra (an extra is only listed, it does not play here nor
/// record progress).
/// </summary>
public sealed class AssignedLessons(LearningActor actor, IDeliveredDays days, ITrainingWindow window, TimeProvider timeProvider)
{
    public async Task<Result<AssignedLesson>> FindAsync(Guid trackId, Guid lessonId, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return participant.Error;

        var (id, tenant) = participant.Value;
        if (await days.FindLessonAsync(tenant, id, trackId, lessonId, cancellationToken) is not { } lesson) return LearningErrors.LessonNotFound;
        if (lesson.EndsAt is { } endsAt && await window.RefuseFrozenAsync(endsAt, cancellationToken) is { } ended) return ended;
        if (DayOpening.Refusal(lesson.OpensOn, timeProvider) is { } closed) return closed;
        return lesson.IsBonus ? BonusLesson.Refused : Result<AssignedLesson>.Success(new AssignedLesson(participant.Value, lesson));
    }
}
