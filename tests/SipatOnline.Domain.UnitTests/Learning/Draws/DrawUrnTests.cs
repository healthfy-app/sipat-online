using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Domain.UnitTests.Learning.Draws;

/// <summary>Who may win a prize draw: who goes into the urn, with how many chances, and on whom each ticket falls.</summary>
public sealed class DrawUrnTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 18, 0, 0, TimeSpan.Zero);
    private static readonly Guid Matriz = Id(101), Filial = Id(102);

    // in the order of the urn, which is the one of the ids
    private static readonly Guid Ana = Id(1), Bia = Id(2), Caio = Id(3), Davi = Id(4), Eva = Id(5);

    [Theory]
    [InlineData(DrawRule.Completed, 3, 3, true)]
    [InlineData(DrawRule.Completed, 2, 3, false)]
    [InlineData(DrawRule.Half, 1, 2, true)]
    [InlineData(DrawRule.Half, 2, 3, true)]
    [InlineData(DrawRule.Half, 1, 3, false)]
    [InlineData(DrawRule.Half, 0, 1, false)]
    [InlineData(DrawRule.Everyone, 0, 3, true)]
    [InlineData(DrawRule.Everyone, 0, 0, false)]
    public void The_rule_says_who_goes_into_the_urn(DrawRule rule, int done, int total, bool goesIn)
    {
        var draw = Draw(DrawMode.Company, rule, DrawChances.One, 1).WithUrn([Person(Ana, null, done, total)]);

        Assert.Equal(goesIn, draw.EntryOf(Ana) is not null);
    }

    [Theory]
    [InlineData(DrawChances.PerDay, 1, 3, 1)]
    [InlineData(DrawChances.One, 1, 1, 1)]
    public void Each_day_finished_is_a_chance_only_when_the_draw_says_so(DrawChances chances, params int[] expected)
    {
        var draw = Draw(DrawMode.Company, DrawRule.Everyone, chances, 1)
            .WithUrn([Person(Ana, null, 1, 3), Person(Bia, null, 3, 3), Person(Caio, null, 0, 3)]);

        Assert.Equal(expected, draw.Entries.Select(entry => entry.Chances));
    }

    /// <summary>
    /// The ticket is drawn by the system, so it is asked for many times: whatever comes out, its holder is the one of this list.
    /// </summary>
    [Fact]
    public void A_ticket_falls_on_who_holds_it()
    {
        Guid[] holders = [Ana, Ana, Ana, Bia, Caio, Caio];
        var draw = Draw(DrawMode.Company, DrawRule.Everyone, DrawChances.PerDay, 2)
            .WithUrn([Person(Caio, null, 2, 3), Person(Bia, null, 1, 3), Person(Ana, null, 3, 3)]);

        for (var time = 0; time < 200; time++)
        {
            var first = draw.Draw(0, Now, "admin").Value;
            Assert.Equal((holders.Length, holders[first.Ticket!.Value]), (first.Tickets!.Value, first.PersonId!.Value));

            // who won leaves the urn with all their tickets
            var left = holders.Where(holder => holder != first.PersonId).ToArray();
            var second = draw.With(first).Draw(1, Now, "admin").Value;
            Assert.Equal((left.Length, left[second.Ticket!.Value]), (second.Tickets!.Value, second.PersonId!.Value));
        }
    }

    [Fact]
    public void By_unit_each_prize_is_among_the_people_of_its_unit()
    {
        var draw = Draw(DrawMode.Unit, DrawRule.Everyone, DrawChances.One, 2, Matriz, Filial).WithUrn(
            [Person(Ana, Filial, 1, 1), Person(Bia, Matriz, 1, 1), Person(Caio, Filial, 1, 1), Person(Davi, Matriz, 1, 1), Person(Eva, null, 1, 1)]);

        Assert.Equal([(1, Matriz), (2, Matriz), (1, Filial), (2, Filial)], draw.Rounds().Select(round => (round.Prize, round.UnitId!.Value)));
        while (draw.Current() is { } round) draw = draw.With(draw.End(round, Now, "admin"));

        Assert.Equal([Bia, Davi], WinnersOf(draw, 0, 1));
        Assert.Equal([Ana, Caio], WinnersOf(draw, 2, 3));
    }

    [Fact]
    public void A_round_is_skipped_only_when_nobody_is_left_in_its_urn()
    {
        var draw = Draw(DrawMode.Unit, DrawRule.Everyone, DrawChances.One, 1, Matriz, Filial).WithUrn([Person(Ana, Matriz, 1, 1)]);

        Assert.Equal(PrizeDrawErrors.RoundNotEmpty, draw.Skip(0, Now, "admin").Error);
        Assert.Equal(PrizeDrawErrors.RoundInvalid, draw.Skip(1, Now, "admin").Error);

        // the only person was of the other unit, and has won
        draw = draw.With(draw.Draw(0, Now, "admin").Value);
        Assert.Equal(PrizeDrawErrors.NobodyLeft, draw.Draw(1, Now, "admin").Error);
        var skipped = draw.Skip(1, Now, "admin").Value;
        Assert.Equal((1, DrawPickKind.Skipped, (Guid?)null), (skipped.Round, skipped.Kind, skipped.PersonId));
    }

    private static IEnumerable<Guid> WinnersOf(PrizeDraw draw, params int[] rounds) =>
        rounds.Select(round => draw.Outcome(round)!.PersonId!.Value).Order();

    private static PrizeDraw Draw(DrawMode mode, DrawRule rule, DrawChances chances, int prizes, params Guid[] units) => PrizeDraw.ByHand(
        new DrawOrigin(Id(201), Id(202), Now, "admin"), new DrawTerms(mode, rule, chances, units), new DrawPrizes([], prizes, []), string.Empty);

    private static DrawCandidate Person(Guid id, Guid? unit, int done, int total) => new(new DrawPerson(id, "Pessoa", unit, null, null), done, total);

    private static Guid Id(int number) => Guid.Parse($"00000000-0000-0000-0000-{number:D12}");
}
