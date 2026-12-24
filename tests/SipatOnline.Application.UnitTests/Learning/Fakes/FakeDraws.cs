using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The draws of a company in memory, for its lists, for the screens and for the one being run.</summary>
internal sealed class FakeDraws(params PrizeDraw[] draws) : IDrawOutlines, IDrawStore
{
    public List<PrizeDraw> Kept { get; } = [.. draws];

    public Task<IReadOnlyList<DrawOutline>> OfCompanyAsync(Guid tenantId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DrawOutline>>([.. Kept.Select(draw => new DrawOutline(draw, draw.Entries.Count))]);

    public Task<IReadOnlyDictionary<Guid, DrawEntry>> EntriesOfAsync(Guid tenantId, Guid personId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, DrawEntry>>(
            Kept.SelectMany(draw => draw.Entries.Where(entry => entry.PersonId == personId).Select(entry => (draw.Id, entry))).ToDictionary());

    public Task<PrizeDraw?> FindAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken) => Task.FromResult(Kept.Find(draw => draw.Id == drawId));

    /// <summary>Every prize has a photo.</summary>
    public Task<DrawPhoto?> PhotoAsync(Guid tenantId, Guid drawId, int prize, CancellationToken cancellationToken) =>
        Task.FromResult<DrawPhoto?>(new DrawPhoto(prize, [1], "image/webp"));

    public Task<bool> TryAddPickAsync(Guid tenantId, Guid drawId, DrawPick pick, CancellationToken cancellationToken)
    {
        var place = Kept.FindIndex(draw => draw.Id == drawId);
        Kept[place] = Kept[place].With(pick);
        return Task.FromResult(true);
    }

    public Task HoldTrainingAsync(Guid sipatEventId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<IReadOnlyList<PrizeDraw>> ListAsync(Guid tenantId, Guid sipatEventId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task AddAsync(PrizeDraw draw, IReadOnlyList<DrawPhoto> photos, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<bool> TryEndAsync(Guid tenantId, Guid drawId, DrawStatus end, DateTimeOffset? publishedAt, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
