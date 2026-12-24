using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The draw itself, on the server: a ticket among all the chances left in the round's urn (<see cref="PrizeDraw.Draw"/>). Every
/// pick is kept in order, an absent winner too. What is asked of a winner who is no longer the one of the round changes
/// nothing: the draw comes back as it is, with who won now.
/// </summary>
public sealed class PickWinner(DrawAccess access, DrawReading reading) : IUseCase<PickWinnerCommand, DrawView>
{
    public async Task<Result<DrawView>> HandleAsync(PickWinnerCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawView>.Failure(manager.Error);
        var found = await access.RunningAsync(manager.Value, command.DrawId, cancellationToken);
        if (!found.IsSuccess) return Result<DrawView>.Failure(found.Error);
        var draw = found.Value;
        if (command.Absent)
        {
            if (command.PersonId is not { } absent) return Result<DrawView>.Failure(DrawErrors.AbsentUnknown);
            // said twice, or on a screen that stopped in time: someone else was already drawn in their place
            if (!draw.IsWonBy(command.Round, absent)) return await ShowAsync(draw, cancellationToken);
            var missed = await access.KeepAsync(draw, draw.Miss(command.Round, absent, access.Now, access.Who), cancellationToken);
            if (!missed.IsSuccess) return Result<DrawView>.Failure(missed.Error);
            draw = missed.Value;
        }
        else if (draw.Outcome(command.Round) is { Kind: DrawPickKind.Winner })
        {
            // asked twice for the same round (a second click): the winner already drawn stays
            return await ShowAsync(draw, cancellationToken);
        }

        var drawn = await access.KeepAsync(draw, draw.Draw(command.Round, access.Now, access.Who), cancellationToken);
        return drawn.IsSuccess ? await ShowAsync(drawn.Value, cancellationToken) : Result<DrawView>.Failure(drawn.Error);
    }

    private async Task<Result<DrawView>> ShowAsync(PrizeDraw draw, CancellationToken cancellationToken) =>
        Result<DrawView>.Success(await reading.ViewAsync(draw.TenantId, draw, cancellationToken));
}
