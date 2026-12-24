using System.Text.Json;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Distribution;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The days a company already has, what people did in them, and the changes written over them.</summary>
internal sealed class FakePublishedDays(PublishedDay? day) : IPublishedDays
{
    /// <summary>The ones asked for by their track; any other track is of the day given.</summary>
    public Dictionary<Guid, PublishedDay> Others { get; } = [];

    public bool Started { get; set; }

    public DayWork Work { get; set; } = new(new HashSet<Guid>(), [], []);

    /// <summary>The lessons about to leave, as they were asked about; null when nobody asked.</summary>
    public IReadOnlyCollection<Guid>? Leaving { get; private set; }

    public List<DayChange> Changes { get; } = [];

    public Task<PublishedDay?> FindAsync(Guid companyId, Guid trackId, LearningContentSnapshot now, CancellationToken cancellationToken) =>
        Task.FromResult(Others.GetValueOrDefault(trackId, day!) is { } kept
            ? kept with { HoldsContent = JsonSerializer.Serialize(kept.Content) == JsonSerializer.Serialize(now) }
            : null);

    public Task<bool> StartedAsync(Guid companyId, PublishedDay day, CancellationToken cancellationToken) => Task.FromResult(Started);

    public Task<DayWork> WorkAsync(Guid companyId, PublishedDay day, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken)
    {
        Leaving = leaving;
        return Task.FromResult(Work);
    }

    public Task ChangeAsync(Guid companyId, PublishedDay day, DayContent next, DayChange change, CancellationToken cancellationToken)
    {
        Changes.Add(change);
        return Task.CompletedTask;
    }
}
