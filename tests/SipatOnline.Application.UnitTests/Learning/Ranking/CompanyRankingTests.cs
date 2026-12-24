using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Application.UnitTests.Learning.Ranking;

/// <summary>The ranking for who administrates the company.</summary>
public sealed class CompanyRankingTests
{
    [Fact]
    public async Task A_unit_has_its_own_numbers_its_sectors_and_its_place_among_the_units()
    {
        var ranking = await new RankingScene().OfCompany(new(PeopleScope.Of([RankingScene.North])));

        Assert.Equal((2, 2, 2, 6, 150, 2), (ranking.Participants, ranking.Players, ranking.Games, ranking.Stars, ranking.Points, ranking.Found));
        Assert.Equal([(1, "Ana Lima", "Norte", "Solda"), (2, "Bia Souza", "Norte", "Pintura")],
            ranking.People.Select(person => (person.Position, person.Name, person.Unit, person.Sector)));
        Assert.Equal(["Solda", "Pintura"], ranking.Sectors.Select(sector => sector.Name));
        Assert.Equal([(1, "Sul"), (2, "Norte")], ranking.Units.Select(unit => (unit.Position, unit.Name)));
    }

    [Fact]
    public async Task Who_got_every_question_wrong_has_played_and_has_no_place()
    {
        var pointless = RankingScene.Davi with { UnitId = RankingScene.South, Games = 2, Stars = 1 };
        var scene = new RankingScene { Boards = new(RankingScene.Board([RankingScene.Ana, RankingScene.Bia, pointless])) };

        var ranking = await scene.OfCompany(new(PeopleScope.Everyone));

        Assert.Equal((3, 3, 4, 7, 150), (ranking.Participants, ranking.Players, ranking.Games, ranking.Stars, ranking.Points));
        Assert.Equal((2, 2), (ranking.Ranked, ranking.Found));
        // the number at the top is the sum of the column of the units
        Assert.Equal(ranking.Players, ranking.Units.Sum(unit => unit.Players));
    }

    [Fact]
    public async Task A_sector_narrows_the_people_and_not_the_sectors_to_compare_it_with()
    {
        var ranking = await new RankingScene().OfCompany(new(PeopleScope.Everyone, RankingScene.Welding, "today"));

        Assert.Equal([(1, "Ana Lima"), (2, "Caio Reis")], ranking.People.Select(person => (person.Position, person.Name)));
        Assert.Equal(3, ranking.Sectors.Count);
    }

    [Fact]
    public async Task A_search_finds_someone_in_the_place_they_are_in()
    {
        var scene = new RankingScene();

        var ranking = await scene.OfCompany(new(PeopleScope.Everyone, Period: "month", Search: "  ANA "));

        Assert.Equal((16, 15, 1), (ranking.Participants, ranking.Players, ranking.Found));
        Assert.Equal((13, RankingScene.Ana.Id), (ranking.People[0].Position, ranking.People[0].Id));
        Assert.Equal(RankingPeriod.All, Assert.Single(scene.Boards.Asked).Period);
    }

    [Theory]
    [InlineData(null, null, 1, 50)]
    [InlineData(-5, 0, 1, 1)]
    [InlineData(240, 5_000, 241, 10)]
    [InlineData(20, 5_000, 21, 200)]
    public async Task The_people_come_a_page_at_a_time(int? skip, int? take, int first, int count)
    {
        var scene = new RankingScene { Boards = new(RankingScene.Board([.. Enumerable.Range(1, 250).Select(number => RankingScene.Player($"Colega {number}", number))])) };

        var ranking = await scene.OfCompany(new(PeopleScope.Everyone, Skip: skip, Take: take));

        Assert.Equal((250, first, count), (ranking.Found, ranking.People[0].Position, ranking.People.Count));
    }

    [Fact]
    public async Task Who_has_no_unit_is_asked_for_apart()
    {
        var ranking = await new RankingScene().OfCompany(new(PeopleScope.Unplaced));

        Assert.Equal((13, 12), (ranking.Participants, ranking.Players));
        Assert.Empty(ranking.Sectors);
    }
}
