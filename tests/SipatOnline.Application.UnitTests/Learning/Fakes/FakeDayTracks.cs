using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The days a company has of a training and the people who are to have them; the journal says when each thing was asked, and of whom.</summary>
internal sealed class FakeDayTracks(ProgramTraining training, List<string> journal) : IDayTracks, IDayAssignments
{
    /// <summary>The ones it had already, by the course each was delivered from.</summary>
    public Dictionary<Guid, Guid> Had { get; } = [];

    public List<(Guid TrackId, string Title, DateOnly? Date, int Position)> Placed { get; } = [];

    /// <summary>What people end up doing in the days while the delivery waits for its turn.</summary>
    public Action? WhileWaiting { get; set; }

    public Task HoldAsync(Guid tenantId, Guid sipatId, CancellationToken token)
    {
        Note("held", (tenantId, sipatId) == (training.TenantId, training.Id));
        WhileWaiting?.Invoke();
        return Task.CompletedTask;
    }

    public Task<Guid?> FindAsync(Guid tenantId, Guid sipatId, Guid courseId, CancellationToken token) =>
        Task.FromResult((tenantId, sipatId) == (training.TenantId, training.Id) && Had.TryGetValue(courseId, out var trackId) ? trackId : (Guid?)null);

    public Task PlaceAsync(Guid tenantId, Guid trackId, ProgramDay day, int position, CancellationToken token)
    {
        Note("placed", tenantId == training.TenantId);
        Placed.Add((trackId, day.Title, day.Date, position));
        return Task.CompletedTask;
    }

    public Task SetOpeningAsync(Guid tenantId, Guid sipatId, CancellationToken token)
    {
        Note("opening", (tenantId, sipatId) == (training.TenantId, training.Id));
        return Task.CompletedTask;
    }

    public Task SaveAsync(CancellationToken token)
    {
        Note("saved", true);
        return Task.CompletedTask;
    }

    public Task<int> CatchUpAsync(Guid tenantId, CancellationToken token)
    {
        Note("given", tenantId == training.TenantId);
        return Task.FromResult(0);
    }

    private void Note(string what, bool its) => journal.Add($"days:{what}{(its ? "" : " of another training")}");
}
