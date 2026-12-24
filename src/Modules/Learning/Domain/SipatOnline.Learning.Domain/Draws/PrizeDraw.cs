using System.Security.Cryptography;
using System.Text;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Draws;

/// <summary>
/// A prize draw of one company in a training, and all that may happen to it: its urn is fixed, its rounds are drawn or
/// skipped one after the other, and it is published. <see cref="UnitIds"/> are the units in it; none is the whole company,
/// with who has no unit. The urn (<see cref="Entries"/>) is fixed when it starts, so the record shows who could win, and
/// <see cref="UrnCode"/> is the fingerprint taken of it then. <see cref="PrizeNames"/> say what each prize is (1st, 2nd...),
/// when the one who runs it said it. <see cref="PhotoPrizes"/> are the prizes that have a photo. A draw set ahead has its
/// <see cref="Name"/>, its <see cref="Time"/> (Brasília) and, once it was put on one, the <see cref="DayId"/> of the
/// training's day it is held on; it waits <see cref="DrawStatus.Scheduled"/>, with no urn, until the platform draws it at
/// that hour of that day. A draw made by hand may have a <see cref="Name"/> too.
/// </summary>
public sealed record PrizeDraw(
    Guid Id,
    Guid TenantId,
    Guid SipatEventId,
    DrawMode Mode,
    DrawRule Rule,
    DrawChances Chances,
    int Prizes,
    IReadOnlyList<Guid> UnitIds,
    DrawStatus Status,
    DateTimeOffset CreatedAt,
    string CreatedBy,
    DateTimeOffset? PublishedAt,
    IReadOnlyList<DrawEntry> Entries,
    IReadOnlyList<DrawPick> Picks,
    IReadOnlyList<string> PrizeNames,
    string UrnCode,
    IReadOnlyList<int> PhotoPrizes,
    string? Name = null,
    Guid? DayId = null,
    TimeOnly? Time = null)
{
    /// <summary>The draws set ahead in one training.</summary>
    public const int MaximumAhead = 20;

    /// <summary>Who drew a draw set ahead: the platform, at its hour.</summary>
    public const string Automatic = AuditActors.System;

    /// <summary>Set ahead with an hour (the platform draws it, once it is on a day), not drawn by hand.</summary>
    public bool IsScheduled => Time is not null;

    /// <summary>One drawn by hand, round by round, once its urn is fixed. Its name may be empty.</summary>
    public static PrizeDraw ByHand(DrawOrigin origin, DrawTerms terms, DrawPrizes prizes, string name) =>
        New(origin, terms, DrawStatus.Running, name.Length == 0 ? null : name).WithPrizes(prizes);

    /// <summary>One the platform draws at an hour, of a day of the training or of none yet.</summary>
    public static PrizeDraw Ahead(DrawOrigin origin, DrawTerms terms, string name, Guid? dayId, TimeOnly time) =>
        New(origin, terms, DrawStatus.Scheduled, name) with { DayId = dayId, Time = time };

    private static PrizeDraw New(DrawOrigin origin, DrawTerms terms, DrawStatus status, string? name) =>
        new(Guid.NewGuid(), origin.TenantId, origin.SipatEventId, terms.Mode, terms.Rule, terms.Chances, 0, terms.UnitIds, status,
            origin.At, origin.By, null, [], [], [], string.Empty, [], name);

    public PrizeDraw WithPrizes(DrawPrizes prizes) =>
        this with { Prizes = prizes.Count, PrizeNames = prizes.Names, PhotoPrizes = [.. prizes.Photos.Select(photo => photo.Prize)] };

    /// <summary>The one that takes the place of another set ahead before: the same draw, of who made it and when.</summary>
    public PrizeDraw InPlaceOf(PrizeDraw? before) =>
        before is null ? this : this with { Id = before.Id, CreatedAt = before.CreatedAt, CreatedBy = before.CreatedBy };

    /// <summary>The people it is among: the ones of its units, or everyone.</summary>
    public PeopleScope Scope() => UnitIds.Count == 0 ? PeopleScope.Everyone : PeopleScope.Of(UnitIds);

    /// <summary>Whether its urn is of someone in this unit: the whole company's is of everyone, even of who is in no unit.</summary>
    public bool IsFor(Guid? unitId) => UnitIds.Count == 0 || (unitId is { } unit && UnitIds.Contains(unit));

    /// <summary>Someone's place in the urn; none when they are not in it, or while there is no urn yet.</summary>
    public DrawEntry? EntryOf(Guid personId) => Entries.FirstOrDefault(entry => entry.PersonId == personId);

    /// <summary>Whether somebody could be in the urns of both.</summary>
    public bool SharesPeopleWith(PrizeDraw other) =>
        UnitIds.Count == 0 || other.UnitIds.Count == 0 || UnitIds.Intersect(other.UnitIds).Any();

    /// <summary>
    /// Whether the participants hear of it. One set ahead that is on no day yet (or whose day left the training) has no
    /// moment, so it is not announced; one given up is as if it had never been.
    /// </summary>
    public bool IsTold(DateTimeOffset? scheduledAt) => Status != DrawStatus.Cancelled && (Status != DrawStatus.Scheduled || scheduledAt is not null);

    /// <summary>The moment of a draw set ahead: its day's date at its hour, in Brasília. Null when its day was taken out of the training or has no date.</summary>
    public DateTimeOffset? MomentOn(IReadOnlyDictionary<Guid, DrawDay> days) =>
        DayId is { } dayId && Time is { } time && days.TryGetValue(dayId, out var day) && day.Date is { } date
            ? new DateTimeOffset(date.ToDateTime(time), Brasilia.Offset)
            : null;

    /// <summary>What a prize is (1 is the first), when its name was given.</summary>
    public string? PrizeName(int prize) => prize >= 1 && prize <= PrizeNames.Count ? PrizeNames[prize - 1] : null;

    /// <summary>With its urn fixed: who the rule puts in it, each with their chances, and its code.</summary>
    public PrizeDraw WithUrn(IEnumerable<DrawCandidate> candidates)
    {
        var entries = candidates.Where(candidate => candidate.Days.Meet(Rule))
            .Select(candidate => new DrawEntry(candidate.Person.PersonId, candidate.Person.UnitId, candidate.DaysDone, candidate.Days.Chances(Chances)))
            .ToArray();
        return this with { Entries = entries, UrnCode = CodeOf(entries) };
    }

    /// <summary>Whether the urn still gives the code taken when the draw started: nobody was put in it or taken out.</summary>
    public bool KeepsItsUrn() => CodeOf(Entries) == UrnCode;

    /// <summary>Every prize to draw, in order: per unit, each unit's prizes one after the other; for the company, the prizes of the one urn.</summary>
    public IReadOnlyList<DrawRound> Rounds()
    {
        var units = Mode == DrawMode.Unit ? UnitIds.Select(unit => (Guid?)unit).ToArray() : [null];
        return units.SelectMany(unit => Enumerable.Range(1, Prizes).Select(prize => (unit, prize)))
            .Select((round, index) => new DrawRound(index, round.prize, round.unit)).ToArray();
    }

    /// <summary>The first round still open; null when every one has its winner or was skipped.</summary>
    public DrawRound? Current() => Rounds().FirstOrDefault(round => Outcome(round.Index) is null);

    /// <summary>
    /// What the round ended with: its winner, or the skip; null while it is open. A winner said to be absent opens the
    /// round again, for someone else to be drawn.
    /// </summary>
    public DrawPick? Outcome(int round) =>
        Picks.Where(pick => pick.Round == round).OrderBy(pick => pick.Order).LastOrDefault() is { Kind: not DrawPickKind.Absent } last ? last : null;

    /// <summary>Who can still be drawn in a round: of its urn, and not drawn before (a winner or an absent one). In the order
    /// of the person's id, always the same, so a ticket drawn falls on the same person when the draw is checked again.</summary>
    public IReadOnlyList<DrawEntry> Urn(DrawRound round)
    {
        var drawn = Picks.Where(pick => pick.PersonId is not null).Select(pick => pick.PersonId!.Value).ToHashSet();
        return Entries.Where(entry => (round.UnitId is null || entry.UnitId == round.UnitId) && !drawn.Contains(entry.PersonId))
            .OrderBy(entry => entry.PersonId).ToArray();
    }

    /// <summary>The winner of the round, which must be the one of the turn and have somebody left in its urn.</summary>
    public Result<DrawPick> Draw(int round, DateTimeOffset at, string by)
    {
        if (Turn(round) is not { } turn) return PrizeDrawErrors.RoundInvalid;
        return Winner(turn, at, by) is { } winner ? Result<DrawPick>.Success(winner) : PrizeDrawErrors.NobodyLeft;
    }

    /// <summary>The end of a round without a winner: only the one of the turn, and only when its urn has nobody left.</summary>
    public Result<DrawPick> Skip(int round, DateTimeOffset at, string by)
    {
        if (Turn(round) is not { } turn) return PrizeDrawErrors.RoundInvalid;
        return Urn(turn).Count > 0 ? PrizeDrawErrors.RoundNotEmpty : Result<DrawPick>.Success(Skipped(turn, at, by));
    }

    /// <summary>Whether this person is the winner of the round now: whoever asks may still have an earlier one on their screen.</summary>
    public bool IsWonBy(int round, Guid personId) => Outcome(round) is { Kind: DrawPickKind.Winner } won && won.PersonId == personId;

    /// <summary>
    /// The winner who was not there, so someone else is drawn: said of this person, and only while the round is theirs. Only of
    /// the last round drawn, before anything else happened after it.
    /// </summary>
    public Result<DrawPick> Miss(int round, Guid personId, DateTimeOffset at, string by) =>
        IsWonBy(round, personId) && !Picks.Any(pick => pick.Round > round)
            ? Result<DrawPick>.Success(new DrawPick(Picks.Count, round, personId, DrawPickKind.Absent, at, By: by))
            : PrizeDrawErrors.RoundInvalid;

    /// <summary>How the round ends when nobody runs the draw: with its winner, or skipped when its urn has nobody left.</summary>
    public DrawPick End(DrawRound round, DateTimeOffset at, string by) => Winner(round, at, by) ?? Skipped(round, at, by);

    public PrizeDraw With(DrawPick pick) => this with { Picks = [.. Picks, pick] };

    /// <summary>With its winners shown to the participants, once every round has its winner or was skipped.</summary>
    public Result<PrizeDraw> Publish(DateTimeOffset at) =>
        Current() is null
            ? Result<PrizeDraw>.Success(this with { Status = DrawStatus.Published, PublishedAt = at })
            : PrizeDrawErrors.Unfinished;

    private DrawRound? Turn(int round) => Current() is { } current && current.Index == round ? current : null;

    private DrawPick Skipped(DrawRound round, DateTimeOffset at, string by) => new(Picks.Count, round.Index, null, DrawPickKind.Skipped, at, By: by);

    /// <summary>
    /// A ticket among all the chances left in the round's urn, from the system's secure randomness, so nobody can choose who
    /// wins; null when its urn has nobody left.
    /// </summary>
    private DrawPick? Winner(DrawRound round, DateTimeOffset at, string by)
    {
        var urn = Urn(round);
        if (urn.Count == 0) return null;
        var tickets = urn.Sum(entry => entry.Chances);
        var ticket = RandomNumberGenerator.GetInt32(tickets);
        return new DrawPick(Picks.Count, round.Index, HolderOf(ticket, urn).PersonId, DrawPickKind.Winner, at, ticket, tickets, by);
    }

    /// <summary>The person a ticket falls on: each one holds as many tickets as their chances, one after the other.</summary>
    private static DrawEntry HolderOf(int ticket, IReadOnlyList<DrawEntry> urn)
    {
        foreach (var entry in urn)
        {
            if (ticket < entry.Chances) return entry;
            ticket -= entry.Chances;
        }

        return urn[^1];
    }

    /// <summary>
    /// The fingerprint of an urn: SHA-256 of each person (id and chances, one per line, in the urn's order), shown as 16
    /// letters in four groups. Taken when the draw starts and shown on the record and to the participants: an urn changed
    /// afterwards no longer gives the same code.
    /// </summary>
    private static string CodeOf(IEnumerable<DrawEntry> entries)
    {
        var text = string.Join('\n', entries.OrderBy(entry => entry.PersonId).Select(entry => $"{entry.PersonId:D}:{entry.Chances}"));
        var hex = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        return string.Join('-', Enumerable.Range(0, 4).Select(group => hex.Substring(group * 4, 4)));
    }
}
