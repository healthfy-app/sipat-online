using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Learning.Application.Lessons;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>One lesson's video (none: the lesson is not theirs) and its picture, with what was asked of it.</summary>
internal sealed class FakeLessonMediaStore(LessonMedia? media, LessonThumbnail? picture = null) : ILessonMediaStore
{
    public (Guid Company, Guid Participant, Guid Lesson)? Asked { get; private set; }

    public TrainingFreeze? Freeze { get; private set; }

    public Task<LessonMedia?> FindAssignedCatalogMediaAsync(
        Guid tenantId, Guid participantId, Guid lessonId, TrainingFreeze freeze, CancellationToken cancellationToken)
    {
        (Asked, Freeze) = ((tenantId, participantId, lessonId), freeze);
        return Task.FromResult(media);
    }

    public Task<LessonThumbnail?> FindThumbnailAsync(Guid videoId, CancellationToken cancellationToken) =>
        Task.FromResult(videoId == media?.VideoId ? picture : null);
}
