using SipatOnline.Learning.Application.Draws.Live;
using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Board;

/// <summary>
/// The company's part of the participants' lists of draws (<see cref="CompanyDraws"/>), read for a whole company opening the
/// list at the same moment (the day of a draw): the first one reads and the others get it for a second, as the draw's screen
/// does while it moves. What is each person's (their days, their place in the urns) is never kept here.
/// </summary>
public sealed class CompanyDrawsReading(IDrawDirectory directory, IDrawOutlines store, DrawReading reading, DrawSchedule schedule, IShortMemory memory)
{
    /// <summary>The company's draws; null when the company has the draw off.</summary>
    public Task<CompanyDraws?> ReadAsync(Guid tenantId, CancellationToken cancellationToken) =>
        memory.KeptAsync($"my-draws:{tenantId:N}", _ => DrawLiveReading.MovingMilliseconds, token => ReadNowAsync(tenantId, token), cancellationToken);

    private async Task<CompanyDraws?> ReadNowAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        if (!await directory.IsOnAsync(tenantId, cancellationToken)) return null;
        var draws = (await store.OfCompanyAsync(tenantId, cancellationToken)).Where(item => item.Draw.Status != DrawStatus.Cancelled).ToArray();
        var trainings = await directory.TrainingsAsync(tenantId, cancellationToken);
        var days = new Dictionary<Guid, IReadOnlyDictionary<Guid, DrawDay>>();
        // the days are read only for a training with draws set ahead, and only of one still there: a draw left behind by a
        // training that was deleted does not take the list from the whole company
        foreach (var training in trainings.Select(item => item.Id).Intersect(draws.Where(item => item.Draw.IsScheduled).Select(item => item.Draw.SipatEventId)))
            days[training] = await schedule.DaysAsync(training, cancellationToken);
        var published = draws.Select(item => item.Draw).Where(draw => draw.Status == DrawStatus.Published).ToArray();
        // the people drawn in every published draw, in one reading
        var people = await reading.DrawnAsync(tenantId, published, cancellationToken);
        var winners = published.ToDictionary(draw => draw.Id, draw => DrawReading.WinnersByRound(draw, people));
        var units = draws.Any(item => item.Draw.Mode == DrawMode.Unit) ? await reading.UnitNamesAsync(tenantId, cancellationToken) : new Dictionary<Guid, string>();
        return new CompanyDraws(trainings, draws, days, winners, units);
    }
}
