using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The days made for a company, as they were written.</summary>
internal sealed class FakeDistributedTracks(List<string> journal) : IDistributedTracks
{
    public List<(LearningTrack Track, LearningTrackRevision Revision, DayContent Content, IReadOnlyList<LearningAssignment> Given)> Made { get; } = [];

    public Task AddAsync(
        LearningTrack track, LearningTrackRevision revision, DayContent content, IReadOnlyList<LearningAssignment> given, CancellationToken token)
    {
        journal.Add("day:add");
        Made.Add((track, revision, content, given));
        return Task.CompletedTask;
    }
}
