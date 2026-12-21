using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>Writes what a new day of a company holds besides the track itself, in the transaction of who calls.</summary>
public interface IDistributedTracks
{
    /// <summary>
    /// Adds, for a track just created from a course: the course it came from, its lessons with the name of the course lesson
    /// ("Aula") each sits in (one per lesson, in order), and the frozen content with the course's cover.
    /// </summary>
    Task AddContentAsync(Guid tenantId, LearningTrack track, LearningTrackRevision revision, Guid sourceCourseId,
        IReadOnlyList<string?> sectionTitles, LearningContentSnapshot content, CancellationToken token);
}
