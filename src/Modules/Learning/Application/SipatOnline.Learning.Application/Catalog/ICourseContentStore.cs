using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>What a training holds. When its videos change, its games follow them (<see cref="GamePlaces"/>).</summary>
public interface ICourseContentStore
{
    /// <summary>Replaces the lessons and the videos inside them. False when a video does not exist.</summary>
    Task<bool> SetStructureAsync(Guid courseId, IReadOnlyList<CourseLessonDraft> lessons, CancellationToken cancellationToken);

    /// <summary>Replaces the videos, in this order; each stays in its lesson. False when a video does not exist.</summary>
    Task<bool> SetVideosAsync(Guid courseId, IReadOnlyList<Guid> videoIds, CancellationToken cancellationToken);
}
