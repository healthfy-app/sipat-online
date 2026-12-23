using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The days made for a company, as they were written.</summary>
internal sealed class FakeDistributedTracks(List<string> journal) : IDistributedTracks
{
    public List<(LearningTrack Track, LearningTrackRevision Revision, DayContent Content)> Made { get; } = [];

    public Task AddAsync(LearningTrack track, LearningTrackRevision revision, DayContent content, CancellationToken token)
    {
        journal.Add("day:add");
        Made.Add((track, revision, content));
        return Task.CompletedTask;
    }
}
