using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Learning.Application.Ranking;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Application.UnitTests.Learning.Ranking;

/// <summary>The ranking by people: who is shown, in which order and with what name and face.</summary>
public sealed class PeopleRankingTests
{
    [Fact]
    public async Task Further_down_someone_sees_the_first_ones_and_their_two_neighbours()
    {
        var scene = new RankingScene();

        var ranking = Assert.IsType<PeopleRanking>((await scene.As(RankingScene.Ana)).Value);

        Assert.Equal([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 13, 14], ranking.People.Select(person => person.Position));
        Assert.Equal((15, 16), (ranking.Ranked, ranking.Participants));
        Assert.Equal(new RankingCard(13, 100, 3, 1, FakeRankingFaces.Avatar(RankingScene.Ana.Id), new PlayerAhead("Colega 01", 1_001)), ranking.Me);
        Assert.Equal("Ana Lima", Assert.Single(ranking.People, person => person.IsMe).Name);
        Assert.Equal([(scene.Company, RankingPeriod.All)], scene.Boards.Asked);
    }

    [Theory]
    [InlineData(null, 13)]
    [InlineData(3, 6)]
    // none of the first ones: only their own place, between the ones beside them
    [InlineData(0, 3)]
    [InlineData(-5, 3)]
    [InlineData(5_000, 15)]
    public async Task They_open_more_of_the_list_but_never_all_of_a_big_company(int? top, int shown)
    {
        var ranking = Assert.IsType<PeopleRanking>((await new RankingScene().As(RankingScene.Ana, new RankingAsked(Top: top))).Value);
        var many = new RankingScene { Boards = new(RankingScene.Board([.. Enumerable.Range(1, 600).Select(number => RankingScene.Player($"Colega {number}", number))])) };

        Assert.Equal(shown, ranking.People.Count);
        Assert.Equal(500, Assert.IsType<PeopleRanking>((await many.Previewed(new RankingAsked(Top: 5_000))).Value).People.Count);
    }

    [Fact]
    public async Task Their_unit_and_their_sector_are_put_in_order_on_their_own()
    {
        var scene = new RankingScene();

        var unit = Assert.IsType<PeopleRanking>((await scene.As(RankingScene.Bia, new RankingAsked(Scope: "unit"))).Value);
        var sector = Assert.IsType<PeopleRanking>((await scene.As(RankingScene.Ana, new RankingAsked(Scope: "sector", Period: "week"))).Value);

        Assert.Equal([(1, "Ana Lima"), (2, "Bia Souza")], unit.People.Select(person => (person.Position, person.Name)));
        Assert.Equal(("unit", 2, "Ana Lima"), (unit.Head.Scope, unit.Participants, unit.Me!.Ahead!.Name));
        // Caio is of the same sector, in the other unit
        Assert.Equal(["Ana Lima"], sector.People.Select(person => person.Name));
        Assert.Equal(("sector", "week"), (sector.Head.Scope, sector.Head.Period));
        Assert.Equal(RankingPeriod.Week, scene.Boards.Asked[^1].Period);
    }

    [Fact]
    public async Task Without_a_unit_and_a_point_they_have_a_card_and_only_the_first_ones_to_see()
    {
        var ranking = Assert.IsType<PeopleRanking>((await new RankingScene().As(RankingScene.Davi, new RankingAsked(Scope: "unit"))).Value);

        Assert.Equal((null, 0, null), (ranking.Me!.Position, ranking.Me.Points, ranking.Me.Ahead));
        Assert.Equal(10, ranking.People.Count);
        Assert.Equal(("all", null, false, false), (ranking.Head.Scope, ranking.Head.MyUnit, ranking.Head.CanScopeUnit, ranking.Head.CanScopeSector));
        Assert.Equal((true, true), (ranking.Head.HasUnits, ranking.Head.HasSectors));
    }

    [Fact]
    public async Task Where_only_first_names_show_nobody_sees_the_face_of_another()
    {
        var scene = new RankingScene { Settings = new() { Kept = new(true, true, FirstNameOnly: true, "Vale") } };

        var ranking = Assert.IsType<PeopleRanking>((await scene.As(RankingScene.Bia, new RankingAsked(Scope: "unit"))).Value);

        Assert.Equal([("Ana", null), ("Bia Souza", FakeRankingFaces.Picture(RankingScene.Bia.Id))], ranking.People.Select(person => (person.Name, person.Picture)));
        Assert.Equal(("Ana", "Vale"), (ranking.Me!.Ahead!.Name, ranking.Head.Prize));
        Assert.Equal([RankingScene.Bia.Id], scene.Faces.PicturesOf);
    }

    [Fact]
    public async Task Only_the_podium_shows_its_characters_and_each_one_sees_their_own()
    {
        var scene = new RankingScene();

        var ranking = Assert.IsType<PeopleRanking>((await scene.As(RankingScene.Ana)).Value);

        Assert.Equal([1, 2, 3], ranking.People.Where(person => person.Avatar is not null).Select(person => person.Position));
        Assert.Equal((4, 13), (scene.Faces.AvatarsOf.Count, scene.Faces.PicturesOf.Count));
        Assert.Contains(RankingScene.Ana.Id, scene.Faces.AvatarsOf);
        Assert.All(ranking.People, person => Assert.NotNull(person.Picture));
    }
}
