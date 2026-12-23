using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.Lessons;

/// <summary>The video of a lesson, only for the participant it is assigned to: every file of a lesson passes here first.</summary>
public sealed class LessonAccess(LearningActor actor, ILessonMediaStore store, ITrainingWindow window)
{
    public async Task<Result<LessonMedia>> MediaAsync(Guid lessonId, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return participant.Error;
        var (participantId, tenant) = participant.Value;

        // the video of a training that ended is not served, when the company has a term
        var freeze = await window.FreezeAsync(cancellationToken);
        return await store.FindAssignedCatalogMediaAsync(tenant.Value, participantId, lessonId, freeze, cancellationToken) is { } media
            ? Result<LessonMedia>.Success(media)
            : LessonMediaErrors.LessonNotFound;
    }
}
