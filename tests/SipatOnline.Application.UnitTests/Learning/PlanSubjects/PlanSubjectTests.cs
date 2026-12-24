using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.PlanSubjects;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.PlanSubjects;

/// <summary>What each plan offers of the catalog, and the assuntos that are of one company.</summary>
public sealed class PlanSubjectTests
{
    private readonly Guid company = Guid.NewGuid();
    private readonly CatalogScene scene = new();
    private readonly FakePlanSubjects subjects;

    public PlanSubjectTests() => subjects = new FakePlanSubjects(scene.Journal);

    [Fact]
    public async Task What_is_published_with_videos_is_offered_and_every_plan_says_what_it_leaves_out()
    {
        var (open, its) = (scene.Course(PlatformCourseStatus.Published, null, scene.Video()), scene.Course(PlatformCourseStatus.Published, null, scene.Video()));
        scene.Course(PlatformCourseStatus.Draft, null, scene.Video());
        scene.Course(PlatformCourseStatus.Published);
        subjects.Owners[its.Id] = company;
        subjects.Excluded[CompanyPlan.Prata] = new HashSet<Guid> { open.Id };

        var offers = (await new GetPlanSubjects(scene.Access, scene.Courses, subjects).HandleAsync(new GetPlanSubjectsQuery(), default)).Value;

        Assert.Equal(new[] { (open.Id, (Guid?)null), (its.Id, company) }.Order(), offers.Subjects.Select(subject => (subject.Course.Id, subject.CompanyId)).Order());
        Assert.Equal(Enum.GetValues<CompanyPlan>(), offers.Excluded.Keys.Order());
        Assert.Equal([open.Id], offers.Excluded[CompanyPlan.Prata]);
        Assert.Empty(offers.Excluded[CompanyPlan.Ouro]);
    }

    [Fact]
    public async Task A_plan_leaves_out_what_the_operation_says_with_its_line()
    {
        var left = Guid.NewGuid();
        var set = new SetPlanSubjects(scene.Access, subjects, scene.Changes);

        Assert.True((await set.HandleAsync(new SetPlanSubjectsCommand("Prata", [left, left]), default)).IsSuccess);
        Assert.Equal([left], subjects.Excluded[CompanyPlan.Prata]);
        Assert.Equal(["begin", "plan:excluded", "audit:plan.subjects.changed", "commit"], scene.Journal);
        var line = Assert.Single(scene.Audit.Records);
        Assert.Equal((null, "plan", "Prata"), (line.TenantId, line.SubjectType, line.SubjectId));

        Assert.True((await set.HandleAsync(new SetPlanSubjectsCommand("Prata", null), default)).IsSuccess);
        Assert.Empty(subjects.Excluded[CompanyPlan.Prata]);
        Assert.Equal(PlanSubjectErrors.PlanInvalid, (await set.HandleAsync(new SetPlanSubjectsCommand("Platina", []), default)).Error);
    }

    [Fact]
    public async Task An_assunto_is_given_to_a_company_in_its_history_and_given_back_to_everyone()
    {
        var course = scene.Course();
        var set = new SetSubjectCompany(scene.Access, scene.Courses, new FakeCompanyDirectory((company, "Empresa Cedro")), subjects, scene.Changes, scene.Lines);

        Assert.True((await set.HandleAsync(new SetSubjectCompanyCommand(course.Id, company), default)).IsSuccess);
        Assert.Equal(company, subjects.Owners[course.Id]);
        Assert.True((await set.HandleAsync(new SetSubjectCompanyCommand(course.Id, null), default)).IsSuccess);
        Assert.Empty(subjects.Owners);

        Assert.Equal([("plan.subject.company.changed", company), ("plan.subject.company.changed", (Guid?)null)],
            scene.Audit.Records.Select(line => (line.Action, line.TenantId?.Value)));
        Assert.Equal(PlanSubjectErrors.SubjectNotFound, (await set.HandleAsync(new SetSubjectCompanyCommand(Guid.NewGuid(), Guid.NewGuid()), default)).Error);
        Assert.Equal(PlanSubjectErrors.CompanyNotFound, (await set.HandleAsync(new SetSubjectCompanyCommand(course.Id, Guid.NewGuid()), default)).Error);
    }

    [Fact]
    public async Task It_is_all_the_operations_to_decide()
    {
        var inside = new CatalogScene(company);

        Assert.Equal(CatalogErrors.Forbidden, (await new GetPlanSubjects(inside.Access, inside.Courses, subjects).HandleAsync(new GetPlanSubjectsQuery(), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await new SetPlanSubjects(inside.Access, subjects, inside.Changes).HandleAsync(new SetPlanSubjectsCommand("Prata", []), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden,
            (await new SetSubjectCompany(inside.Access, inside.Courses, new FakeCompanyDirectory(), subjects, inside.Changes, inside.Lines)
                .HandleAsync(new SetSubjectCompanyCommand(inside.Course().Id, null), default)).Error);
        Assert.Empty(inside.Journal);
    }
}
