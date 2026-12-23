using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Lessons;

/// <summary>The video of a lesson, only for the participant it is assigned to: every file of a lesson passes here first.</summary>
public sealed class LessonAccess(ITenantContext tenantContext, ICurrentActor actor, ILessonMediaStore store, TrainingWindow window)
{
    public async Task<Result<LessonMedia>> MediaAsync(Guid lessonId, CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || !Guid.TryParse(actor.UserId, out var participantId) || participantId == Guid.Empty)
            return LessonMediaErrors.ParticipantUnknown;

        // the video of a training that ended is not served, when the company has a term
        var freeze = await window.FreezeAsync(cancellationToken);
        return await store.FindAssignedCatalogMediaAsync(tenant.Value, participantId, lessonId, freeze, cancellationToken) is { } media
            ? Result<LessonMedia>.Success(media)
            : LessonMediaErrors.LessonNotFound;
    }
}
