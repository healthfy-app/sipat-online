using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Reach;
using SipatOnline.Learning.Application.Reports;

namespace SipatOnline.Application.UnitTests.Learning.Reports;

public sealed class ParticipantOutcomesTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly Guid Person = Guid.NewGuid();
    private static readonly HashSet<Guid> People = [Person];
    private readonly FakeOutcomeReads reads = new();

    [Fact]
    public async Task Who_administrates_reads_only_the_trainings_they_see()
    {
        var seen = new HashSet<Guid> { Guid.NewGuid() };
        var reach = new FakeReach(People, seen);
        var outcomes = new GetParticipantOutcomes(new LearningActor(new FakeTenantContext(Company), FakeCurrentActor.Administrator), reach, reach, reads);

        Assert.Equal(FakeOutcomeReads.Outcomes, (await outcomes.HandleAsync(new(Person), CancellationToken.None)).Value);
        Assert.Same(seen, reads.Trainings);
        Assert.Equal(LearningErrors.ReportedPersonNotFound, (await outcomes.HandleAsync(new(Guid.NewGuid()), CancellationToken.None)).Error);
    }

    [Fact]
    public void The_numbers_are_of_the_games_listed()
    {
        Assert.Equal(2, FakeOutcomeReads.Outcomes.CompletedActivities);
        Assert.Equal(1, FakeOutcomeReads.Outcomes.SkippedActivities);
    }

    [Fact]
    public async Task Outside_a_company_the_panel_is_refused()
    {
        var reach = new FakeReach(People);
        var outcomes = new GetParticipantOutcomes(new LearningActor(new FakeTenantContext(null), FakeCurrentActor.Administrator), reach, reach, reads);

        Assert.Equal(LearningErrors.TenantRequired, (await outcomes.HandleAsync(new(Person), CancellationToken.None)).Error);
    }

    [Fact]
    public async Task The_operation_reads_every_training_of_a_company_that_exists()
    {
        var access = new CompanyLearningAccess(new FakeCompanyDirectory((Company, "Empresa Cedro")), FakeCurrentActor.Operator, new FakeTenantContext(null));
        var outcomes = new GetCompanyParticipantOutcomes(access, new FakeReach(People), reads);

        Assert.True((await outcomes.HandleAsync(new(Company, Person), CancellationToken.None)).IsSuccess);
        Assert.Null(reads.Trainings);
        Assert.Equal(LearningErrors.CompanyNotFound, (await outcomes.HandleAsync(new(Guid.NewGuid(), Person), CancellationToken.None)).Error);
        Assert.Equal(LearningErrors.ReportedPersonNotFound, (await outcomes.HandleAsync(new(Company, Guid.NewGuid()), CancellationToken.None)).Error);
    }
}
