using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.PlanSubjects;

namespace SipatOnline.Application.UnitTests.Learning.Programs;

/// <summary>What the plan of the company of the request leaves out, read once.</summary>
public sealed class ProgramPlanTests
{
    private readonly Guid company = Guid.NewGuid();
    private readonly Guid others = Guid.NewGuid();
    private readonly Guid own = Guid.NewGuid();

    [Fact]
    public async Task Without_a_company_nothing_is_hidden()
    {
        var (subjects, videos) = (new FakePlanSubjects([]), new FakePrivateVideos(others, own));
        subjects.Owners[others] = Guid.NewGuid();
        var plan = new ProgramPlan(new FakeTenantContext(null), new FakeCompanyPlans(CompanyPlan.Bronze), subjects, videos);

        Assert.Empty(await plan.HiddenSubjectsAsync(default));
        Assert.Empty(await plan.HiddenVideosAsync(default));
        Assert.Equal((0, 0), (subjects.Reads, videos.Reads));
    }

    [Theory]
    [InlineData(CompanyPlan.Diamante, true)]
    [InlineData(CompanyPlan.Ouro, false)]
    public async Task Its_own_videos_and_assuntos_and_the_games_are_of_the_plan_that_has_them(CompanyPlan has, bool diamond)
    {
        var subjects = new FakePlanSubjects([]);
        subjects.Owners[own] = company;
        subjects.Owners[others] = Guid.NewGuid();
        var plan = new ProgramPlan(new FakeTenantContext(company), new FakeCompanyPlans(has), subjects, new FakePrivateVideos(others, own));

        Guid[] hidden = diamond ? [others] : [others, own];
        Assert.Equal(hidden.Order(), (await plan.HiddenSubjectsAsync(default)).Order());
        Assert.Equal(hidden.Order(), (await plan.HiddenVideosAsync(default)).Order());
        Assert.Equal(diamond, await plan.HasGamesAsync(default));
    }

    [Fact]
    public async Task It_is_read_once_however_many_times_it_is_asked()
    {
        var (subjects, videos) = (new FakePlanSubjects([]), new FakePrivateVideos(others, own));
        var plan = new ProgramPlan(new FakeTenantContext(company), new FakeCompanyPlans(CompanyPlan.Diamante), subjects, videos);

        for (var time = 0; time < 3; time++)
        {
            await plan.HiddenSubjectsAsync(default);
            await plan.HiddenVideosAsync(default);
        }

        Assert.Equal((1, 1), (subjects.Reads, videos.Reads));
    }

    [Fact]
    public void What_the_plan_leaves_out_does_not_touch_the_companys_own_assuntos()
    {
        var (left, its, theirs) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var owners = new Dictionary<Guid, Guid> { [its] = company, [theirs] = Guid.NewGuid() };

        Assert.Equal(new[] { left, theirs }.Order(), HiddenSubjects.Of(company, internalVideos: true, new HashSet<Guid> { left, its }, owners).Order());
        Assert.Equal(new[] { left, its, theirs }.Order(), HiddenSubjects.Of(company, internalVideos: false, new HashSet<Guid> { left }, owners).Order());
    }
}
