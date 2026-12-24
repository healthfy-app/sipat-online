using SipatOnline.Learning.Application.Ranking;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Application.UnitTests.Learning.Ranking;

/// <summary>The dispute between the units and between the sectors.</summary>
public sealed class GroupRankingTests
{
    [Fact]
    public async Task The_units_go_by_the_points_per_person_and_mine_is_told()
    {
        var ranking = Assert.IsType<GroupRanking>((await new RankingScene().As(RankingScene.Ana, new RankingAsked("unit", "unit"))).Value);

        Assert.Equal([("Sul", 80), ("Norte", 75)], ranking.Groups.Select(group => (group.Name, group.Average)));
        Assert.Equal((2, 80, "Norte"), (ranking.Ranked, ranking.Best, ranking.Mine!.Name));
        // the units dispute the whole company, whatever part of it was asked for
        Assert.Equal(("unit", "all"), (ranking.Head.By, ranking.Head.Scope));
    }

    [Fact]
    public async Task A_sector_is_mine_only_inside_my_unit()
    {
        var scene = new RankingScene();

        var everywhere = Assert.IsType<GroupRanking>((await scene.As(RankingScene.Caio, new RankingAsked("sector"))).Value);
        var mine = Assert.IsType<GroupRanking>((await scene.As(RankingScene.Bia, new RankingAsked("sector", "unit"))).Value);
        // the sectors dispute the company or a unit: inside one of them there is only one
        var narrowed = Assert.IsType<GroupRanking>((await scene.As(RankingScene.Bia, new RankingAsked("sector", "sector"))).Value);

        Assert.Equal([("Solda", "Norte"), ("Solda", "Sul"), ("Pintura", "Norte")], everywhere.Groups.Select(group => (group.Name, group.Within)));
        Assert.Equal(("Solda", "Sul"), (everywhere.Mine!.Name, everywhere.Mine.Within));
        Assert.Equal([("Solda", "Norte"), ("Pintura", "Norte")], mine.Groups.Select(group => (group.Name, group.Within)));
        Assert.Equal((2, "Pintura"), (mine.Mine!.Position, mine.Mine.Name));
        Assert.Equal(("all", 3), (narrowed.Head.Scope, narrowed.Ranked));
    }

    [Fact]
    public async Task Where_the_company_hid_the_dispute_there_are_only_people()
    {
        var scene = new RankingScene { Settings = new() { Kept = new(true, ShowGroups: false, false, null) } };

        foreach (var by in new[] { "unit", "sector", "planeta" })
        {
            var ranking = Assert.IsType<PeopleRanking>((await scene.As(RankingScene.Ana, new RankingAsked(by))).Value);
            Assert.Equal(("people", false), (ranking.Head.By, ranking.Head.ShowGroups));
        }
    }

    [Fact]
    public async Task With_nobody_in_a_unit_there_is_no_group_and_nothing_to_reach()
    {
        var scene = new RankingScene { Boards = new(RankingScene.Board([RankingScene.Davi])) };

        var ranking = Assert.IsType<GroupRanking>((await scene.As(RankingScene.Davi, new RankingAsked("unit"))).Value);

        Assert.Equal((0, 0, null), (ranking.Ranked, ranking.Best, ranking.Mine));
    }
}
