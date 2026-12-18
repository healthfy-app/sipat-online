using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The record of a draw for who runs it (only of the units they reach): to check that nobody was put in or taken out
/// after it started, and that each winner is the one their ticket falls on.
/// </summary>
public sealed class GetDrawRecord(DrawAccess access, DrawReading reading, IDrawDirectory directory) : IUseCase<DrawRecordQuery, DrawRecord>
{
    private const string Operation = "Operação SIPAT Online";

    private const string Automatic = "Sorteio automático, na hora marcada";
    private const string Gone = "Pessoa desativada";

    public async Task<Result<DrawRecord>> HandleAsync(DrawRecordQuery query, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawRecord>.Failure(manager.Error);
        var found = await access.DrawAsync(manager.Value, query.DrawId, cancellationToken);
        if (!found.IsSuccess) return Result<DrawRecord>.Failure(found.Error);
        var draw = found.Value;
        var tenantId = manager.Value.Company.Value;
        var view = await reading.ViewAsync(tenantId, draw, cancellationToken);

        var actors = draw.Picks.Select(pick => pick.By).Append(draw.CreatedBy).OfType<string>()
            .Select(by => Guid.TryParse(by, out var id) ? id : Guid.Empty).Where(id => id != Guid.Empty);
        var people = await directory.PeopleAsync(tenantId, draw.Entries.Select(entry => entry.PersonId).Concat(actors).Distinct().ToArray(), cancellationToken);
        string name(Guid? id) => id is { } person && people.TryGetValue(person, out var found) ? found.Name : Gone;
        string actor(string? by) => by == DrawRules.Automatic ? Automatic : Guid.TryParse(by, out var id) && people.TryGetValue(id, out var found) ? found.Name : Operation;

        var urn = draw.Entries.OrderBy(entry => entry.PersonId).Select(entry => people.TryGetValue(entry.PersonId, out var person)
            ? new DrawRecordEntry(person.Name, person.UnitName, person.SectorName, entry.DaysDone, entry.Chances)
            : new DrawRecordEntry(Gone, null, null, entry.DaysDone, entry.Chances)).ToArray();
        var rounds = view.Rounds.ToDictionary(round => round.Index);
        var events = draw.Picks.OrderBy(pick => pick.Order).Select(pick => new DrawRecordEvent(pick.Order + 1, pick.At, rounds[pick.Round].Prize,
            rounds[pick.Round].PrizeName, rounds[pick.Round].UnitName, pick.Kind, pick.PersonId is null ? null : name(pick.PersonId),
            pick.Ticket + 1, pick.Tickets, actor(pick.By))).ToArray();
        return Result<DrawRecord>.Success(new DrawRecord(view, actor(draw.CreatedBy), urn, events));
    }
}
