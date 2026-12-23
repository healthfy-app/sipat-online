using System.Security.Cryptography;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// How a round ends, whoever draws it (a person round by round, or the platform at the hour): a ticket among all the chances
/// left in its urn, from the system's secure randomness, so nobody can choose who wins.
/// </summary>
public static class DrawTicket
{
    /// <summary>The winner of the round, with the ticket drawn; null when its urn has nobody left.</summary>
    public static DrawPick? Winner(PrizeDraw draw, DrawRound round, DateTimeOffset at, string by)
    {
        var urn = DrawRules.Urn(draw, round);
        if (urn.Count == 0) return null;
        var tickets = urn.Sum(entry => entry.Chances);
        var ticket = RandomNumberGenerator.GetInt32(tickets);
        return new DrawPick(draw.Picks.Count, round.Index, DrawRules.Choose(urn, ticket).PersonId, DrawPickKind.Winner, at, ticket, tickets, by);
    }

    /// <summary>The end of a round with nobody left to draw.</summary>
    public static DrawPick Skip(PrizeDraw draw, DrawRound round, DateTimeOffset at, string by) =>
        new(draw.Picks.Count, round.Index, null, DrawPickKind.Skipped, at, By: by);
}
