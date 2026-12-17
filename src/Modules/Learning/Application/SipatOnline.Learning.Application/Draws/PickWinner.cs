using System.Security.Cryptography;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The draw itself, on the server: a ticket among all the chances left in the round's urn, from the system's secure
/// randomness, so nobody can choose who wins from the screen. Every pick is kept in order, an absent winner too.
/// </summary>
public sealed class PickWinner(DrawAccess access, IDrawStore store, DrawReading reading, TimeProvider clock) : IUseCase<PickWinnerCommand, DrawView>
{
    public async Task<Result<DrawView>> HandleAsync(PickWinnerCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawView>.Failure(manager.Error);
        var found = await access.RunningAsync(manager.Value, command.DrawId, cancellationToken);
        if (!found.IsSuccess) return Result<DrawView>.Failure(found.Error);
        var draw = found.Value;
        var tenantId = manager.Value.Company.Value;
        var order = draw.Picks.Count;

        if (command.Absent)
        {
            // only the winner of the last round drawn, before anything else happened after it
            if (DrawRules.Outcome(draw, command.Round) is not { Kind: DrawPickKind.Winner, PersonId: { } absent } || draw.Picks.Any(pick => pick.Round > command.Round))
            {
                return Result<DrawView>.Failure(DrawErrors.RoundInvalid);
            }

            var away = new DrawPick(order++, command.Round, absent, DrawPickKind.Absent, clock.GetUtcNow(), By: access.Who);
            if (!await store.TryAddPickAsync(tenantId, draw.Id, away, cancellationToken)) return Result<DrawView>.Failure(DrawErrors.Busy);
            draw = draw with { Picks = [.. draw.Picks, away] };
        }
        else if (DrawRules.Outcome(draw, command.Round) is { Kind: DrawPickKind.Winner })
        {
            // asked twice for the same round (a second click): the winner already drawn stays
            return Result<DrawView>.Success(await reading.ViewAsync(tenantId, draw, cancellationToken));
        }

        if (DrawRules.Current(draw) is not { } round || round.Index != command.Round) return Result<DrawView>.Failure(DrawErrors.RoundInvalid);
        var urn = DrawRules.Urn(draw, round);
        if (urn.Count == 0) return Result<DrawView>.Failure(DrawErrors.EmptyPool);
        var tickets = urn.Sum(entry => entry.Chances);
        var ticket = RandomNumberGenerator.GetInt32(tickets);
        var winner = DrawRules.Choose(urn, ticket);
        var pick = new DrawPick(order, round.Index, winner.PersonId, DrawPickKind.Winner, clock.GetUtcNow(), ticket, tickets, access.Who);
        if (!await store.TryAddPickAsync(tenantId, draw.Id, pick, cancellationToken)) return Result<DrawView>.Failure(DrawErrors.Busy);
        return Result<DrawView>.Success(await reading.ViewAsync(tenantId, draw with { Picks = [.. draw.Picks, pick] }, cancellationToken));
    }
}
