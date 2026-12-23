using SipatOnline.Learning.Application.Ranking;

namespace SipatOnline.Application.UnitTests.Learning.Ranking;

public sealed class RankingOrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 2, 0, 0, TimeSpan.Zero);
    private static readonly Guid North = Guid.NewGuid(), South = Guid.NewGuid(), Welding = Guid.NewGuid();

    [Fact]
    public void People_go_by_points_then_stars_then_who_got_there_first_and_nobody_without_a_point_is_placed()
    {
        var late = Player("Ana", 50, 3, Now);
        var early = Player("Bia", 50, 3, Now.AddMinutes(-5));
        var starred = Player("Caio", 50, 4, Now);
        var none = Player("Davi", 0, 0, null);

        var ranked = RankingOrder.Rank([late, early, starred, none]);

        Assert.Equal(["Caio", "Bia", "Ana"], ranked.Select(item => item.Player.Name));
        Assert.Equal([1, 2, 3], ranked.Select(item => item.Position));
    }

    [Fact]
    public void Units_go_by_points_per_person_counting_who_did_not_play()
    {
        var board = Board(
            Player("Ana", 100, 3, Now, North), Player("Bia", 0, 0, null, North),
            Player("Caio", 60, 3, Now, South));

        var units = RankingOrder.RankUnits(board.Players, board);

        Assert.Equal(["South", "North"], units.Select(unit => unit.Name));
        Assert.Equal(50, units[1].Average);
        Assert.Equal(1, units[1].Players);
        Assert.Equal(2, units[1].Members);
    }

    [Fact]
    public void A_sector_competes_inside_its_unit()
    {
        var board = Board(Player("Ana", 10, 1, Now, North, Welding), Player("Bia", 30, 1, Now, South, Welding));

        var sectors = RankingOrder.RankSectors(board.Players, board);

        Assert.Equal(["South", "North"], sectors.Select(sector => sector.Within));
        Assert.All(sectors, sector => Assert.Equal("Welding", sector.Name));
    }

    [Fact]
    public void Today_starts_at_midnight_in_Brasilia_and_anything_unknown_is_since_always()
    {
        Assert.Equal(new DateTimeOffset(2026, 12, 20, 3, 0, 0, TimeSpan.Zero), RankingPeriod.Since(RankingPeriod.Today, Now));
        Assert.Equal(Now.AddDays(-7), RankingPeriod.Since(RankingPeriod.Week, Now));
        Assert.Equal(RankingPeriod.All, RankingPeriod.Of("month"));
        Assert.Null(RankingPeriod.Since(RankingPeriod.Of(null), Now));
    }

    [Fact]
    public void The_prize_is_kept_trimmed_and_short() =>
        Assert.Equal([null, "Vale", new string('x', 200)],
            new[] { "   ", " Vale ", new string('x', 250) }.Select(prize => new RankingSettings(true, true, false, prize).Tidied().Prize));

    private static RankingPlayer Player(string name, int points, int stars, DateTimeOffset? reached, Guid? unit = null, Guid? sector = null) =>
        new(Guid.NewGuid(), name, unit, sector, points, stars, points > 0 ? 1 : 0, reached);

    private static RankingBoard Board(params RankingPlayer[] players) =>
        RankingBoard.Of(players, new Dictionary<Guid, string> { [North] = "North", [South] = "South" }, new Dictionary<Guid, string> { [Welding] = "Welding" });
}
