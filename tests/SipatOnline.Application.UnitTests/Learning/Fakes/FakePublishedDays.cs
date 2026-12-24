using System.Text.Json;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The day a company already has, what people did in it, and the changes written over it.</summary>
internal sealed class FakePublishedDays(PublishedDay? day) : IPublishedDays
{
    public bool Started { get; init; }

    public DayWork Work { get; init; } = new(new HashSet<Guid>(), [], []);

    /// <summary>The lessons about to leave, as they were asked about; null when nobody asked.</summary>
    public IReadOnlyCollection<Guid>? Leaving { get; private set; }

    public List<DayChange> Changes { get; } = [];

    public Task<PublishedDay?> FindAsync(Guid companyId, Guid trackId, LearningContentSnapshot now, CancellationToken cancellationToken) =>
        Task.FromResult(day is null ? null : day with { HoldsContent = JsonSerializer.Serialize(day.Content) == JsonSerializer.Serialize(now) });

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
