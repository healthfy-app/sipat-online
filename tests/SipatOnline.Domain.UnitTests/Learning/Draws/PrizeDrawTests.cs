using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Domain.UnitTests.Learning.Draws;

/// <summary>The rounds of a prize draw: whose absence may be marked, and until when.</summary>
public sealed class PrizeDrawTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 18, 0, 0, TimeSpan.Zero);
    private static readonly Guid Ana = Guid.NewGuid(), Bia = Guid.NewGuid();

    [Fact]
    public void Only_the_winner_the_round_has_now_may_be_said_to_be_absent()
    {
        var draw = Draw([Won(0, Ana)]);
        var missed = draw.Miss(0, Ana, Now, "admin").Value;

        Assert.Equal((1, 0, Ana, DrawPickKind.Absent), (missed.Order, missed.Round, missed.PersonId, missed.Kind));
        Assert.Equal(PrizeDrawErrors.RoundInvalid, draw.Miss(0, Bia, Now, "admin").Error);
        Assert.Equal(PrizeDrawErrors.RoundInvalid, draw.Miss(1, Ana, Now, "admin").Error);
    }

    [Fact]
    public void Once_another_round_was_drawn_the_ones_before_it_stay()
    {
        var draw = Draw([Won(0, Ana), Won(1, Bia)]);

        Assert.True(draw.IsWonBy(0, Ana));
        Assert.Equal(PrizeDrawErrors.RoundInvalid, draw.Miss(0, Ana, Now, "admin").Error);
        Assert.True(draw.Miss(1, Bia, Now, "admin").IsSuccess);
    }

    private static PrizeDraw Draw(DrawPick[] picks) => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DrawMode.Company, DrawRule.Everyone, DrawChances.One, 2, [], DrawStatus.Running, Now, "admin", null,
        [new(Ana, null, 1, 1), new(Bia, null, 1, 1)], [.. picks.Select((pick, order) => pick with { Order = order })], [], "CODE", []);

    private static DrawPick Won(int round, Guid person) => new(0, round, person, DrawPickKind.Winner, Now, 0, 1, "admin");
}
