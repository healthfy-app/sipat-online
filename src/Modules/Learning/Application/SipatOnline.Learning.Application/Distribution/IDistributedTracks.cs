using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>Writes a new day of a company, made from a course, in the transaction of who calls.</summary>
public interface IDistributedTracks
{
    /// <summary>
    /// Adds the day and the course it came from, its published revision, its lessons with the name of the course lesson
    /// ("Aula") each sits in (one per lesson, in order), and the frozen content with the course's cover.
    /// </summary>
    Task AddAsync(LearningTrack track, LearningTrackRevision revision, Guid sourceCourseId,
        IReadOnlyList<string?> sectionTitles, LearningContentSnapshot content, CancellationToken token);
}
