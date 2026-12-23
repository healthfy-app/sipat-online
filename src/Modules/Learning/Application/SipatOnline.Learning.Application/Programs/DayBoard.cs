using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The days of a training as the board has them, kept as the Títulos of what it holds: a day has the id of its Título.</summary>
public sealed class DayBoard(ITrainingGrids grids, ModelCheckpoints models)
{
    public async Task<IReadOnlyList<ProgramDay>> ReadAsync(Guid courseId, CancellationToken cancellationToken) =>
        (await grids.FindAsync(courseId, cancellationToken)).Days();

    /// <summary>
    /// Writes the days (not saved yet): a day that was there keeps its Título, a new one gets its own, one taken out goes.
    /// A video new in the training brings the games in the middle it has in the models.
    /// </summary>
    public async Task WriteAsync(Guid courseId, IReadOnlyList<ProgramDay> days, CancellationToken cancellationToken)
    {
        // a Título of another training stays there: a day that came with its id gets one of its own
        var taken = await grids.TakenAsync(courseId, [.. days.Select(day => day.Id)], cancellationToken);
        ProgramDay[] own = [.. days.Select(day => taken.Contains(day.Id) ? day with { Id = Guid.NewGuid() } : day)];
        var added = await grids.ChangeAsync(courseId, grid => grid.WithDays(own), cancellationToken);
        await models.BringAsync(courseId, added, cancellationToken);
    }

    /// <summary>Keeps the days written, and whatever else the change had pending.</summary>
    public Task SaveAsync(CancellationToken cancellationToken) => grids.SaveAsync(cancellationToken);
}
