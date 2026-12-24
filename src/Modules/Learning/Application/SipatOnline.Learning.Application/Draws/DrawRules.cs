using System.Security.Cryptography;
using System.Text;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>The rules of the draw, apart from where it is kept: who goes into the urn, with how many chances, the rounds, and the pick.</summary>
public static class DrawRules
{
    public const int MaxPrizes = 10;

    public const int MaxPrizeName = 80;

    /// <summary>The draws set ahead in one training, and the letters of each name.</summary>
    public const int MaxScheduled = 20, MaxScheduledName = 80;

    /// <summary>Who drew a draw set ahead: the platform, at its hour.</summary>
    public const string Automatic = AuditActors.System;

    /// <summary>
    /// The seconds between a draw being published and its screens starting to show the winners: time for every screen to
    /// learn of it, so all of them show each winner at the same moment.
    /// </summary>
    public const int RevealSeconds = 7;

    /// <summary>The name of a draw as typed, on one line and trimmed; empty when none was given.</summary>
    public static string Name(string? name) => string.Join(' ', (name ?? string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>The names of the prizes as typed: each on one line and trimmed; none when no prize was named.</summary>
    public static IReadOnlyList<string> PrizeNames(IReadOnlyList<string>? names) =>
        names is null || names.All(string.IsNullOrWhiteSpace) ? [] : names.Select(name => string.Join(' ', (name ?? string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries))).ToArray();

    /// <summary>What a prize is (1 is the first), when its name was given.</summary>
    public static string? PrizeName(PrizeDraw draw, int prize) => prize >= 1 && prize <= draw.PrizeNames.Count ? draw.PrizeNames[prize - 1] : null;

    // the screen sends each photo already made small (800 px); ten of them fit in what the proxy takes in one request (2 MB)
    public const int MaxPhotoBytes = 120_000;

    /// <summary>The type of a photo by its first bytes: PNG, JPEG or WebP; null for anything else.</summary>
    public static string? PhotoType(ReadOnlySpan<byte> data) =>
        data.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]) ? "image/png"
        : data.Length > 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF ? "image/jpeg"
        : data.Length > 12 && data.StartsWith("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8) ? "image/webp"
        : null;

    /// <summary>Every prize of a draw with its name and the address of its photo, under <paramref name="draws"/> (<see cref="DrawAddresses"/>).</summary>
    public static IReadOnlyList<DrawPrizeView> Prizes(PrizeDraw draw, string draws) =>
        Enumerable.Range(1, draw.Prizes).Select(prize => new DrawPrizeView(prize, PrizeName(draw, prize),
            draw.PhotoPrizes.Contains(prize) ? DrawAddresses.Photo(draws, draw.Id, prize) : null)).ToArray();

    private static readonly char[] Separators = [' ', '\t', '\r', '\n'];

    /// <summary>
    /// Whether a day of the training counts for a draw held on one of its days (both from 1): the days up to it do, and so
    /// does a day with no place in the training. Every day counts for a draw on no day.
    /// </summary>
    public static bool Counts(int? dayPosition, int? heldOn) => heldOn is null || dayPosition is null || dayPosition <= heldOn;

    /// <summary>Whether someone with these days of the training goes into the urn. Who was given no day is never in it.</summary>
    public static bool Eligible(int daysDone, int daysTotal, DrawRule rule) => daysTotal > 0 && rule switch
    {
        DrawRule.Completed => daysDone >= daysTotal,
        DrawRule.Half => daysDone > 0 && daysDone * 2 >= daysTotal,
        _ => true,
    };

    public static int Weight(int daysDone, DrawChances chances) => chances == DrawChances.PerDay ? Math.Max(1, daysDone) : 1;

    /// <summary>The urn the rule makes of these people: who goes into it, each with their chances.</summary>
    public static IReadOnlyList<DrawEntry> Entries(IEnumerable<DrawCandidate> candidates, DrawRule rule, DrawChances chances) =>
        candidates.Where(candidate => Eligible(candidate.DaysDone, candidate.DaysTotal, rule))
            .Select(candidate => new DrawEntry(candidate.Person.PersonId, candidate.Person.UnitId, candidate.DaysDone, Weight(candidate.DaysDone, chances)))
            .ToArray();

    /// <summary>Every prize to draw, in order: per unit, each unit's prizes one after the other; for the company, the prizes of the one urn.</summary>
    public static IReadOnlyList<DrawRound> Rounds(PrizeDraw draw)
    {
        var units = draw.Mode == DrawMode.Unit ? draw.UnitIds.Select(unit => (Guid?)unit).ToArray() : [null];
        return units.SelectMany(unit => Enumerable.Range(1, draw.Prizes).Select(prize => (unit, prize)))
            .Select((round, index) => new DrawRound(index, round.prize, round.unit)).ToArray();
    }

    /// <summary>Who can still be drawn in a round: of its urn, and not drawn before (a winner or an absent one). In the order
    /// of the person's id, always the same, so a ticket drawn falls on the same person when the draw is checked again.</summary>
    public static IReadOnlyList<DrawEntry> Urn(PrizeDraw draw, DrawRound round)
    {
        var drawn = draw.Picks.Where(pick => pick.PersonId is not null).Select(pick => pick.PersonId!.Value).ToHashSet();
        return draw.Entries.Where(entry => (round.UnitId is null || entry.UnitId == round.UnitId) && !drawn.Contains(entry.PersonId))
            .OrderBy(entry => entry.PersonId).ToArray();
    }

    /// <summary>
    /// What the round ended with: its winner, or the skip; null while it is open. A winner said to be absent opens the
    /// round again, for someone else to be drawn.
    /// </summary>
    public static DrawPick? Outcome(PrizeDraw draw, int round) =>
        draw.Picks.Where(pick => pick.Round == round).OrderBy(pick => pick.Order).LastOrDefault() is { Kind: not DrawPickKind.Absent } last ? last : null;

    /// <summary>The first round still open; null when every one has its winner or was skipped.</summary>
    public static DrawRound? Current(PrizeDraw draw) => Rounds(draw).FirstOrDefault(round => Outcome(draw, round.Index) is null);

    /// <summary>The person a ticket falls on: each one holds as many tickets as their chances, one after the other.</summary>
    public static DrawEntry Choose(IReadOnlyList<DrawEntry> urn, int ticket)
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
    public static string UrnCode(IEnumerable<DrawEntry> entries)
    {
        var text = string.Join('\n', entries.OrderBy(entry => entry.PersonId).Select(entry => $"{entry.PersonId:D}:{entry.Chances}"));
        var hex = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        return string.Join('-', Enumerable.Range(0, 4).Select(group => hex.Substring(group * 4, 4)));
    }
}
