using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The draws set ahead, in memory; each one held and published goes to the journal.</summary>
internal sealed class FakeScheduledDraws(List<string> journal, params PrizeDraw[] draws) : IScheduledDrawStore
{
    public Dictionary<Guid, PrizeDraw> Kept { get; } = draws.ToDictionary(draw => draw.Id);

    /// <summary>What someone else does between the look at the waiting draws and the moment one is held.</summary>
    public Action? Meanwhile { get; set; }

    /// <summary>The draws whose result cannot be written.</summary>
    public HashSet<Guid> Broken { get; } = [];

    public Task<PrizeDraw?> HoldAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken)
    {
        Meanwhile?.Invoke();
        journal.Add("hold");
        return Task.FromResult(Kept.GetValueOrDefault(drawId) is { Status: DrawStatus.Scheduled } draw ? draw : null);
    }

    public Task<IReadOnlyList<PrizeDraw>> ScheduledAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PrizeDraw>>(Kept.Values.Where(draw => draw.Status == DrawStatus.Scheduled).ToArray());

    public Task PublishAsync(PrizeDraw drawn, CancellationToken cancellationToken)
    {
        if (Broken.Contains(drawn.Id)) throw new IOException("The database went away.");
        journal.Add("publish");
        Kept[drawn.Id] = drawn;
        return Task.CompletedTask;
    }

    public Task SaveScheduledAsync(PrizeDraw draw, IReadOnlyList<DrawPhoto> photos, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<bool> DeleteScheduledAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken) => throw new NotSupportedException();
}
