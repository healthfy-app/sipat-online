using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Distribution;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>Where the people of a company are, who started which days, and the days given to them and taken from them.</summary>
internal sealed class FakeAssignedDays(List<string> journal) : IMissingDays, IAssignedDays
{
    public List<PlacedParticipant> Places { get; } = [];

    /// <summary>Who watched or played something, whatever the day.</summary>
    public HashSet<Guid> Started { get; } = [];

    /// <summary>What there is to give, whoever it is asked for.</summary>
    public List<LiveTrack> Missing { get; } = [];

    /// <summary>Who days were asked for (null: everyone), and of which training (null: all of them).</summary>
    public List<(Guid[]? People, Guid? SipatId)> Asked { get; } = [];

    public List<(Guid TrackId, Guid PersonId)> Removed { get; } = [];

    public Task<IReadOnlyList<LiveTrack>> GiveAsync(
        Guid tenantId, IReadOnlyCollection<Guid>? participantIds, Guid? onlySipatId, CancellationToken token)
    {
        Asked.Add((participantIds?.ToArray(), onlySipatId));
        return Task.FromResult<IReadOnlyList<LiveTrack>>(Missing);
    }

    public Task<IReadOnlyList<PlacedParticipant>> PlacesAsync(Guid tenantId, IReadOnlyCollection<Guid>? participantIds, CancellationToken token) =>
        Task.FromResult<IReadOnlyList<PlacedParticipant>>([.. Places.Where(person => participantIds is null || participantIds.Contains(person.Id))]);

    public Task HoldAsync(IReadOnlyCollection<Guid> trackIds, CancellationToken token)
    {
        journal.Add($"hold:{trackIds.Count}");
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Guid>> StartedAsync(
        Guid tenantId, IReadOnlyCollection<Guid> trackIds, IReadOnlyCollection<Guid> participantIds, CancellationToken token)
    {
        journal.Add("started");
        return Task.FromResult<IReadOnlyList<Guid>>([.. participantIds.Where(Started.Contains)]);
    }

    public Task<int> RemoveAsync(
        Guid tenantId, IReadOnlyCollection<Guid> trackIds, IReadOnlyCollection<Guid> participantIds, CancellationToken token)
    {
        journal.Add("remove");
        Removed.AddRange(trackIds.SelectMany(track => participantIds.Select(person => (track, person))));
        return Task.FromResult(trackIds.Count * participantIds.Count);
    }
}
