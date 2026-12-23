using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Participation;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application.Reports;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Application.UnitTests.Learning.Reports;

public sealed class ParticipationReportTests
{
    private static readonly Guid Unit = Guid.NewGuid();
    private static readonly CompanyReach Coordinator = CompanyReach.Coordinator([Unit]);
    private readonly ParticipationScene scene = new() { Role = PlatformRoles.ClientAdmin };

    [Fact]
    public async Task An_administrator_reads_everyone_of_every_training()
    {
        var reads = new FakeParticipationReads(Row(Guid.NewGuid()), Row(Guid.NewGuid()));

        var rows = await List(CompanyReach.Administrator, new FakeReach(new HashSet<Guid>()), reads, PeopleScope.Unplaced);

        Assert.Equal(2, rows.Value.Count);
        Assert.Same(PeopleScope.Unplaced, reads.Scope);
    }

    [Fact]
    public async Task A_coordinator_reads_only_their_units_and_the_trainings_they_see()
    {
        var seen = Guid.NewGuid();
        var reads = new FakeParticipationReads(Row(seen), Row(Guid.NewGuid()), Row(null));

        var rows = await List(Coordinator, new FakeReach(new HashSet<Guid>(), new HashSet<Guid> { seen }), reads, PeopleScope.Everyone);

        Assert.Equal(seen, Assert.Single(rows.Value).SipatEventId);
        Assert.Equal([Unit], reads.Scope!.Units);
    }

    [Fact]
    public async Task A_collaborator_reads_nobody()
    {
        var reach = new FakeReach(new HashSet<Guid>());

        Assert.Equal(LearningErrors.ReportForbidden, (await List(CompanyReach.Collaborator, reach, new(), PeopleScope.Everyone)).Error);
        Assert.Equal(LearningErrors.ReportForbidden, (await Person(CompanyReach.Collaborator, reach, new())).Error);
        Assert.Equal(LearningErrors.ReportForbidden, (await Days(CompanyReach.Collaborator, new())).Error);
    }

    [Fact]
    public async Task The_report_of_a_person_has_the_days_of_the_trainings_seen_in_the_order_of_the_rows()
    {
        var (first, second, hidden) = (scene.Give(lessons: ParticipationScene.Lesson()), scene.Give(), scene.Give());
        var reads = new FakeParticipationReads(Of(second), Of(first), Of(hidden));
        var reach = new FakeReach(new HashSet<Guid> { scene.Participant.Id }, new HashSet<Guid> { first.SipatEventId, second.SipatEventId });

        var report = (await Person(Coordinator, reach, reads)).Value;

        Assert.Equal([second.TrackId, first.TrackId], report.Tracks.Select(day => day.Track.Id));
        Assert.Equal((scene.Participant.Id, "123", "Ana"), (report.ParticipantId, report.LoginIdentifier, report.DisplayName));
        // who manages sees every day, whether the training ended or the day did not open
        Assert.Equal(TrainingFreeze.None, scene.Days.Freeze);
    }

    [Fact]
    public async Task Someone_out_of_a_coordinator_s_units_is_as_if_they_did_not_exist() =>
        Assert.Equal(LearningErrors.ReportedPersonNotFound, (await Person(Coordinator, new FakeReach(new HashSet<Guid>()), new())).Error);

    [Fact]
    public async Task Someone_with_no_training_yet_has_an_empty_report()
    {
        var report = (await Person(CompanyReach.Administrator, new FakeReach(new HashSet<Guid>()), new())).Value;

        Assert.Equal((scene.Participant.Id, string.Empty, string.Empty), (report.ParticipantId, report.LoginIdentifier, report.DisplayName));
        Assert.Empty(report.Tracks);
    }

    [Fact]
    public async Task Every_day_of_the_company_is_only_for_who_reaches_all_of_it()
    {
        var reads = new FakeParticipationReads { Days = { new(Guid.NewGuid(), Guid.NewGuid(), "Dia 1", null, 1, 3, true) } };

        Assert.Equal(reads.Days, (await Days(CompanyReach.Administrator, reads)).Value);
        Assert.Equal(LearningErrors.ReportForbidden, (await Days(Coordinator, reads)).Error);
    }

    private static LearningParticipantProgress Row(Guid? training) =>
        new(Guid.NewGuid(), "123", "Ana", Guid.NewGuid(), "Dia 1", ParticipationScene.Now, 3, 1, 33, false, SipatEventId: training);

    private LearningParticipantProgress Of(DeliveredDay day) =>
        Row(day.SipatEventId) with { ParticipantId = scene.Participant.Id, TrackId = day.TrackId };

    private Task<Result<IReadOnlyList<LearningParticipantProgress>>> List(CompanyReach who, FakeReach reach, FakeParticipationReads reads, PeopleScope scope) =>
        new ListParticipation(new FakeCompanyReach(who), scene.Actor, reach, reads).HandleAsync(new(scope), CancellationToken.None);

    private Task<Result<LearningParticipantReport>> Person(CompanyReach who, FakeReach reach, FakeParticipationReads reads) =>
        new GetParticipantReport(new FakeCompanyReach(who), scene.Actor, reach, reach, reads, scene.Days)
            .HandleAsync(new(scene.Participant.Id), CancellationToken.None);

    private Task<Result<IReadOnlyList<LearningTrackSummary>>> Days(CompanyReach who, FakeParticipationReads reads) =>
        new ListCompanyTracks(new FakeCompanyReach(who), scene.Actor, reads).HandleAsync(new(), CancellationToken.None);
}
