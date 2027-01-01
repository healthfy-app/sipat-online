using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Ranking;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Application.UnitTests.Learning.Ranking;

/// <summary>The people behind each number of the company's ranking.</summary>
public sealed class RankingHeadcountTests
{
    private static readonly RankingPlayer Davi = RankingScene.Davi with { UnitId = RankingScene.South, SectorId = RankingScene.Welding, Games = 2, Stars = 1 };
    private static readonly RankingPlayer Eva = RankingScene.Player("Eva Nunes", 0, RankingScene.North, RankingScene.Painting);

    private readonly RankingScene scene = new() { Boards = new(RankingScene.Board([RankingScene.Ana, RankingScene.Bia, RankingScene.Caio, Davi, Eva])) };

    [Fact]
    public async Task Each_number_has_as_many_people_as_it_says()
    {
        var ranking = await scene.OfCompany(new(PeopleScope.Everyone));

        Assert.Equal(ranking.Participants, (await PeopleAsync(null)).TotalCount);
        Assert.Equal(ranking.Players, (await PeopleAsync(RankingHeadcount.Players)).TotalCount);
        Assert.Equal(ranking.Participants - ranking.Ranked, (await PeopleAsync(RankingHeadcount.Pointless)).TotalCount);
        foreach (var group in ranking.Units.Concat(ranking.Sectors))
        {
            var unit = PeopleScope.Asked(group.UnitId, group.UnitId is null);
            Assert.Equal(group.Members, (await PeopleAsync(null, unit, group.SectorId)).TotalCount);
            Assert.Equal(group.Players, (await PeopleAsync(RankingHeadcount.Players, unit, group.SectorId)).TotalCount);
        }
    }

    [Fact]
    public async Task They_come_in_the_order_of_the_dispute_and_who_has_no_point_after_who_has()
    {
        var people = await PeopleAsync(null);

        Assert.Equal(["Ana Lima", "Caio Reis", "Bia Souza", "Davi Melo", "Eva Nunes"], people.Items.Select(person => person.Person));
        Assert.Equal(new CountedPerson(RankingScene.Ana.Id, "Ana Lima", "Norte", "Solda", 1, 3, 100), people.Items[0]);
    }

    [Theory]
    [InlineData("games", true, "Davi Melo")]
    [InlineData("name", true, "Eva Nunes")]
    [InlineData("points", false, "Davi Melo")]
    [InlineData("unit", true, "Caio Reis")]
    [InlineData("login", null, "Ana Lima")]
    public async Task A_title_puts_them_in_another_order_and_the_dispute_decides_a_draw(string column, bool? descending, string first) =>
        Assert.Equal(first, (await PeopleAsync(null, list: ListAsked.Of(0, 2, null, column, descending))).Items[0].Person);

    [Fact]
    public async Task They_are_looked_for_by_name_and_come_a_page_at_a_time()
    {
        Assert.Equal("Bia Souza", Assert.Single((await PeopleAsync(null, list: ListAsked.Of(null, null, " BÍA ", null, null))).Items).Person);

        var second = await PeopleAsync(null, list: ListAsked.Of(2, 2, null, null, null));
        Assert.Equal((5, "Bia Souza", "Davi Melo"), (second.TotalCount, second.Items[0].Person, second.Items[1].Person));
    }

    [Fact]
    public async Task They_are_of_the_period_of_the_number()
    {
        await PeopleAsync(null, period: "week");

        Assert.Equal((scene.Company, RankingPeriod.Week), Assert.Single(scene.Boards.Asked));
    }

    private async Task<Page<CountedPerson>> PeopleAsync(string? headcount, PeopleScope? scope = null, Guid? sector = null, ListAsked? list = null, string? period = null) =>
        (await new ListRankingPeople(scene.Tenant, scene.Boards).HandleAsync(
            new(scope ?? PeopleScope.Everyone, sector, period, headcount, list ?? ListAsked.Of(null, null, null, null, null)), default)).Value;
}
