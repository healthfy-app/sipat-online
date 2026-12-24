using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>Writes a new day of a company in the transaction of who calls.</summary>
public interface IDistributedTracks
{
    /// <summary>
    /// Adds the day and the Título it came from, its published revision, its lessons, the frozen content with the training's
    /// cover, and who it is given to.
    /// </summary>
    Task AddAsync(LearningTrack track, LearningTrackRevision revision, DayContent content, IReadOnlyList<LearningAssignment> given, CancellationToken token);
}
