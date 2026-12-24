using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Ranking;
using SipatOnline.Learning.Application;

namespace SipatOnline.Application.UnitTests.Learning.Ranking;

/// <summary>Who sees the ranking, and while it is closed.</summary>
public sealed class RankingDoorTests
{
    private static readonly RankingSettings Closed = new(Visible: false, ShowGroups: true, FirstNameOnly: false, Prize: null);

    [Fact]
    public async Task Closed_only_who_administrates_the_whole_company_sees_it()
    {
        var scene = new RankingScene { Settings = new() { Kept = Closed } };

        Assert.IsType<ClosedRanking>((await scene.As(RankingScene.Ana)).Value);
        Assert.IsType<ClosedRanking>((await scene.As(RankingScene.Ana, reach: CompanyReach.Coordinator([RankingScene.North]))).Value);
        Assert.Empty(scene.Boards.Asked);
        Assert.IsType<PeopleRanking>((await scene.As(RankingScene.Ana, reach: CompanyReach.Administrator)).Value);
        Assert.IsType<PeopleRanking>((await scene.Previewed()).Value);
    }

    [Fact]
    public async Task A_plan_without_games_has_no_ranking_for_anyone()
    {
        var scene = new RankingScene { Settings = new() { InPlan = false } };

        Assert.IsType<ClosedRanking>((await scene.As(RankingScene.Ana, reach: CompanyReach.Administrator)).Value);
        Assert.IsType<ClosedRanking>((await scene.Previewed()).Value);
        Assert.Empty(scene.Boards.Asked);
    }

    [Fact]
    public async Task The_operation_has_no_card_and_no_unit_of_its_own()
    {
        var scene = new RankingScene();

        var people = Assert.IsType<PeopleRanking>((await scene.Previewed(new RankingAsked(Scope: "unit"))).Value);
        var units = Assert.IsType<GroupRanking>((await scene.Previewed(new RankingAsked("unit"))).Value);

        Assert.Equal((null, "all", 10), (people.Me, people.Head.Scope, people.People.Count));
        Assert.DoesNotContain(people.People, person => person.IsMe);
        Assert.Null(units.Mine);
    }

    [Fact]
    public async Task Outside_a_company_there_is_none()
    {
        var scene = new RankingScene();
        var outside = new FakeTenantContext(null);
        var reading = new RankingReading(scene.Boards, scene.Faces);
        var reach = new FakeCompanyReach(CompanyReach.Operation);

        Refuse(await new GetRanking(new LearningActor(outside, FakeCurrentActor.Operator), reach, scene.Settings, reading).HandleAsync(new(new()), default));
        // someone the platform cannot name is of no company either
        Refuse(await new GetRanking(new LearningActor(scene.Tenant, FakeCurrentActor.NamelessOperator), reach, scene.Settings, reading)
            .HandleAsync(new(new()), default));
        Refuse(await new PreviewRanking(outside, scene.Settings, reading).HandleAsync(new(new()), default));
        Refuse(await new GetCompanyRanking(outside, scene.Boards).HandleAsync(new(PeopleScope.Everyone), default));
        Refuse(await new GetRankingSettings(outside, scene.Settings).HandleAsync(new(), default));
        Refuse(await scene.Saving(outside).HandleAsync(new(Closed), default));

        Assert.True(scene.Settings.Kept.Visible);
        Assert.Empty(scene.Boards.Asked);
    }

    [Fact]
    public async Task The_settings_are_kept_tidy_and_answered_as_they_were_kept()
    {
        var scene = new RankingScene();

        var saved = await scene.Saving(scene.Tenant).HandleAsync(new(Closed with { Prize = "  Vale-presente " }), default);

        Assert.Equal(Closed with { Prize = "Vale-presente" }, saved.Value);
        Assert.Equal(["begin", "ranking:save", "audit:learning.ranking.settings_changed", "commit"], scene.Journal);
        Assert.Equal(saved.Value, (await new GetRankingSettings(scene.Tenant, scene.Settings).HandleAsync(new(), default)).Value);
        Assert.Equal(RankingWords.Changed(new RankingSettings(Visible: true, ShowGroups: true, FirstNameOnly: false, Prize: null), saved.Value), Assert.Single(scene.Audit.Records).Detail);
        Assert.Contains("prêmio: Vale-presente", scene.Audit.Records[0].Detail, StringComparison.Ordinal);

        // saved again as it was, there is nothing to tell
        Assert.Equal(saved.Value, (await scene.Saving(scene.Tenant).HandleAsync(new(saved.Value), default)).Value);
        Assert.Single(scene.Audit.Records);
    }

    private static void Refuse<T>(Result<T> result) where T : notnull => Refused.With(result, "learning.ranking.company_required", ErrorKind.Forbidden);
}
