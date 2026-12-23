using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Tracks;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Learning.Tracks;

/// <summary>An administrator making the days of a company's training one by one.</summary>
internal sealed class TrackScene
{
    public static readonly DateTimeOffset Now = new(2027, 3, 10, 15, 0, 0, TimeSpan.Zero);
    private readonly FixedClock clock = new(Now);

    public TrackScene(string role = PlatformRoles.ClientAdmin, bool ended = false)
    {
        Store = new FakeTrackStore(Company, Journal);
        Store.Trainings.Add(Training);
        Store.People.Add(Person);
        Audit = new FakeAuditTrail(Journal);
        var who = new FakeCurrentActor(role, "admin-1");
        var tenant = new FakeTenantContext(Company.Value);
        Actor = new LearningActor(tenant, who);
        var window = new TrainingWindow(new FakeCompanyAccess(new CompanyAccess(new DateOnly(2027, 4, 10))), who, clock);
        Changes = new LearningChanges(Actor, new AuditedChange(new FakeUnitOfWork(Journal), Audit),
            new ProgramAccess(tenant, new OneTraining(Now.AddDays(ended ? -1 : 7)), window), clock);
    }

    public TenantId Company { get; } = new(Guid.NewGuid());

    public Guid Training { get; } = Guid.NewGuid();

    public Guid Person { get; } = Guid.NewGuid();

    /// <summary>What was written, in order.</summary>
    public List<string> Journal { get; } = [];

    public FakeTrackStore Store { get; }

    public FakeAuditTrail Audit { get; }

    public LearningActor Actor { get; }

    private LearningChanges Changes { get; }

    /// <summary>A day already in the company, published with one video when asked, and what was written so far forgotten.</summary>
    public LearningTrack Day(bool published, int draftVideos = 0)
    {
        var track = LearningTrack.Create(Company, Training, "Dia 1", null, Now).Value;
        var revision = LearningTrackRevision.CreateDraft(track.Id, Company, 1, Now).Value;
        for (var video = 0; video < (published ? 1 : draftVideos); video++) Assert.True(revision.AddLesson("Abertura", null, "catalog:x", 60_000).IsSuccess);
        if (published)
        {
            Assert.True(revision.Publish(Now).IsSuccess);
            Assert.True(track.PublishRevision(revision).IsSuccess);
        }

        Store.Add(track, revision);
        Journal.Clear();
        return track;
    }

    public Task<Result<LearningTrack>> CreateAsync(Guid training, string? title = "Dia 1") =>
        new CreateTrack(Actor, Store, Changes, clock).HandleAsync(new(training, title, null), CancellationToken.None);

    public Task<Result<LearningLesson>> AddLessonAsync(Guid track, string? title = "Abertura") =>
        new AddLesson(Actor, Store, Changes).HandleAsync(new(track, title, null, "catalog:x", 60_000), CancellationToken.None);

    public Task<Result<LearningTrackRevision>> PublishAsync(Guid track) =>
        new PublishTrack(Actor, Store, Changes, clock).HandleAsync(new(track), CancellationToken.None);

    public Task<Result<LearningTrackRevision>> ReviseAsync(Guid track) =>
        new CreateTrackRevision(Actor, Store, Changes, clock).HandleAsync(new(track), CancellationToken.None);

    public Task<Result<SipatOnline.Learning.Domain.Assignments.LearningAssignment>> AssignAsync(Guid track, Guid person) =>
        new AssignTrack(Actor, Store, Store, Changes, clock).HandleAsync(new(track, person), CancellationToken.None);

    public Task<Result<LearningTrackDraft>> DraftAsync(Guid track) => new GetTrackDraft(Actor, Store).HandleAsync(new(track), CancellationToken.None);
}
