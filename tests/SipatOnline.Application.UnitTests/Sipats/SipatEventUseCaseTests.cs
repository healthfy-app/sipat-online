using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Sipats.Application.Window;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Application.UnitTests.Sipats;

/// <summary>The training use cases: who may, in which company, what is saved with what, and what a refusal leaves behind.</summary>
public sealed class SipatEventUseCaseTests
{
    private static readonly DateTimeOffset CurrentTime = new(2026, 10, 21, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task An_administrator_creates_a_draft_for_the_company_of_the_request_and_it_is_audited()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        var world = new World(tenantId, PlatformRoles.ClientAdmin);

        var result = await world.Create().HandleAsync(CreateRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value.TenantId);
        Assert.Equal(SipatEventStatus.Draft, result.Value.Status);
        Assert.Same(result.Value, Assert.Single(world.Store.Events));
        Assert.Equal("sipat.created", Assert.Single(world.Audit.Records).Action);
        Assert.True(world.UnitOfWork.Committed);
    }

    [Fact]
    public async Task Who_it_is_for_is_handed_to_the_store_with_the_training()
    {
        var unit = Guid.NewGuid();
        var world = new World(new TenantId(Guid.NewGuid()), PlatformRoles.ClientAdmin);

        var result = await world.Create().HandleAsync(CreateRequest() with { Targets = [new SipatEventTarget(unit, null)] }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(new SipatEventTarget(unit, null), Assert.Single(world.Store.LastTargets!));
    }

    [Fact]
    public async Task A_refused_audience_creates_and_audits_nothing()
    {
        var world = new World(new TenantId(Guid.NewGuid()), PlatformRoles.ClientAdmin);
        // a company with units says who it is for: nothing said is refused
        world.Audiences.HasUnits = true;

        var result = await world.Create().HandleAsync(CreateRequest(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("sipat.audience.required", result.Error.Code);
        Assert.Empty(world.Store.Events);
        Assert.Empty(world.Audit.Records);
        Assert.False(world.UnitOfWork.Committed);
    }

    [Fact]
    public async Task One_without_a_title_is_refused_by_the_domain_in_portuguese()
    {
        var world = new World(new TenantId(Guid.NewGuid()), PlatformRoles.ClientAdmin);

        var result = await world.Create().HandleAsync(CreateRequest() with { Title = " " }, CancellationToken.None);

        Assert.Equal(SipatEventErrors.TitleRequired, result.Error);
        Assert.Empty(world.Store.Events);
    }

    [Fact]
    public async Task A_participant_may_not_create_one()
    {
        var world = new World(new TenantId(Guid.NewGuid()), PlatformRoles.Participant);

        var result = await world.Create().HandleAsync(CreateRequest(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("sipat.forbidden", result.Error.Code);
        Assert.Equal(ErrorKind.Forbidden, result.Error.Kind);
        Assert.Empty(world.Store.Events);
    }

    [Fact]
    public async Task The_list_is_the_store_s_page()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        var world = new World(tenantId, PlatformRoles.ClientAdmin);
        var training = CreateEvent(tenantId);
        world.Store.Events.Add(training);

        var result = await world.List().HandleAsync(new ListSipatEventsRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.TotalCount);
        Assert.Equal(training.Id, Assert.Single(result.Value.Items).Id);
    }

    [Theory]
    [InlineData(-1, 50)]
    [InlineData(0, 0)]
    [InlineData(0, 101)]
    public async Task A_page_out_of_bounds_is_refused_in_portuguese(int offset, int limit)
    {
        var world = new World(new TenantId(Guid.NewGuid()), PlatformRoles.ClientAdmin);

        var result = await world.List().HandleAsync(new ListSipatEventsRequest(offset, limit), CancellationToken.None);

        Assert.Equal("sipat.invalid_page", result.Error.Code);
        Assert.Equal("A paginação deve ter deslocamento não negativo e limite entre 1 e 100.", result.Error.Message);
        Assert.Equal(0, world.Store.Reads);
    }

    // without a company the company filter is off: the store would answer with every company's trainings
    [Fact]
    public async Task Without_a_company_nothing_is_read()
    {
        var world = new World(null, PlatformRoles.ClientAdmin);
        var training = CreateEvent(new TenantId(Guid.NewGuid()));
        world.Store.Events.Add(training);

        var listed = await world.List().HandleAsync(new ListSipatEventsRequest(), CancellationToken.None);
        var found = await world.Get().HandleAsync(new GetSipatEventQuery(training.Id), CancellationToken.None);

        Assert.Equal("tenant.context.required", listed.Error.Code);
        Assert.Equal("tenant.context.required", found.Error.Code);
        Assert.Equal(0, world.Store.Reads);
    }

    [Fact]
    public async Task One_that_is_not_there_is_not_found()
    {
        var world = new World(new TenantId(Guid.NewGuid()), PlatformRoles.ClientAdmin);

        var result = await world.Get().HandleAsync(new GetSipatEventQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal("sipat.not_found", result.Error.Code);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }

    [Fact]
    public async Task Publishing_a_draft_is_audited()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        var world = new World(tenantId, PlatformRoles.ClientAdmin);
        var training = CreateEvent(tenantId);
        world.Store.Events.Add(training);

        var result = await world.Publish().HandleAsync(new PublishSipatEventCommand(training.Id), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(SipatEventStatus.Published, result.Value.Status);
        Assert.Equal("sipat.published", Assert.Single(world.Audit.Records).Action);
        Assert.Same(training, Assert.Single(world.Store.Saved));
    }

    [Fact]
    public async Task Cancelling_twice_is_a_conflict_and_records_nothing()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        var world = new World(tenantId, PlatformRoles.ClientAdmin);
        var training = CreateEvent(tenantId);
        world.Store.Events.Add(training);

        var first = await world.Cancel().HandleAsync(new CancelSipatEventCommand(training.Id), CancellationToken.None);
        var second = await world.Cancel().HandleAsync(new CancelSipatEventCommand(training.Id), CancellationToken.None);
        var back = await world.Reactivate().HandleAsync(new ReactivateSipatEventCommand(training.Id), CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.Equal("sipat.cancelled", second.Error.Code);
        Assert.Equal(ErrorKind.Conflict, second.Error.Kind);
        Assert.Equal(SipatEventStatus.Draft, back.Value.Status);
        Assert.Equal(new[] { "sipat.cancelled", "sipat.reactivated" }, world.Audit.Records.Select(record => record.Action));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_coordinator_changes_only_the_trainings_that_are_theirs(bool theirs)
    {
        var tenantId = new TenantId(Guid.NewGuid());
        var world = new World(tenantId, PlatformRoles.Participant, CompanyReach.Coordinator([Guid.NewGuid()]));
        world.Store.Owned = theirs;
        var training = CreateEvent(tenantId);
        world.Store.Events.Add(training);

        var renamed = await world.Update().HandleAsync(
            new UpdateSipatEventCommand(training.Id, CreateRequest() with { Title = "Outro nome" }), CancellationToken.None);
        var published = await world.Publish().HandleAsync(new PublishSipatEventCommand(training.Id), CancellationToken.None);

        Assert.Equal(theirs, renamed.IsSuccess);
        Assert.Equal(theirs, published.IsSuccess);
        if (theirs) return;
        Assert.Equal("sipat.forbidden", renamed.Error.Code);
        Assert.Equal("sipat.forbidden", published.Error.Code);
        Assert.Equal(SipatEventStatus.Draft, training.Status);
        Assert.Empty(world.Audit.Records);
    }

    [Fact]
    public async Task A_change_that_breaks_the_dates_saves_nothing()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        var world = new World(tenantId, PlatformRoles.ClientAdmin);
        var training = CreateEvent(tenantId);
        world.Store.Events.Add(training);

        var result = await world.Update().HandleAsync(
            new UpdateSipatEventCommand(training.Id, CreateRequest() with { EndsAt = CurrentTime }), CancellationToken.None);

        Assert.Equal("sipat.schedule.invalid", result.Error.Code);
        Assert.Empty(world.Store.Saved);
        Assert.Empty(world.Audit.Records);
    }

    [Fact]
    public async Task An_ended_training_of_a_company_with_a_term_stays_as_it_was()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        var world = new World(tenantId, PlatformRoles.ClientAdmin) { Term = new CompanyAccess(DateOnly.FromDateTime(CurrentTime.AddDays(10).Date)) };
        // its last day was yesterday: the panel saves the UTC midnight that began today
        var ended = SipatEvent.Reconstitute(Guid.NewGuid(), tenantId, "SIPAT", null, CurrentTime.AddDays(-3), new DateTimeOffset(CurrentTime.Date, TimeSpan.Zero),
            CurrentTime.AddDays(-5), SipatEventStatus.Cancelled).Value;
        world.Store.Events.Add(ended);

        var renamed = await world.Update().HandleAsync(
            new UpdateSipatEventCommand(ended.Id, CreateRequest() with { Title = "Outro nome" }), CancellationToken.None);
        var back = await world.Reactivate().HandleAsync(new ReactivateSipatEventCommand(ended.Id), CancellationToken.None);

        Assert.Equal("sipat.training_ended", renamed.Error.Code);
        Assert.Equal("sipat.training_ended", back.Error.Code);
        Assert.Equal(SipatEventStatus.Cancelled, ended.Status);
        Assert.Empty(world.Store.Saved);
        Assert.Empty(world.Audit.Records);
    }

    [Fact]
    public async Task No_training_ends_after_the_company_s_last_day()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        // open through tomorrow: a training may end at the midnight after it, and not a day later
        var world = new World(tenantId, PlatformRoles.ClientAdmin) { Term = new CompanyAccess(DateOnly.FromDateTime(CurrentTime.AddDays(1).Date)) };
        var training = CreateEvent(tenantId);
        world.Store.Events.Add(training);

        var created = await world.Create().HandleAsync(CreateRequest() with { EndsAt = CurrentTime.AddDays(3) }, CancellationToken.None);
        var moved = await world.Update().HandleAsync(
            new UpdateSipatEventCommand(training.Id, CreateRequest() with { EndsAt = CurrentTime.AddDays(3) }), CancellationToken.None);

        Assert.Equal("sipat.training_after_access", created.Error.Code);
        Assert.Equal(ErrorKind.Conflict, moved.Error.Kind);
        Assert.Single(world.Store.Events);
        Assert.Empty(world.Store.Saved);
        Assert.Empty(world.Audit.Records);
    }

    [Fact]
    public async Task One_still_running_past_a_shortened_term_is_cancelled_and_brought_back_but_not_published()
    {
        var tenantId = new TenantId(Guid.NewGuid());
        // open through today; the training runs until after tomorrow
        var world = new World(tenantId, PlatformRoles.ClientAdmin) { Term = new CompanyAccess(DateOnly.FromDateTime(CurrentTime.Date)) };
        var training = CreateEvent(tenantId);
        world.Store.Events.Add(training);

        var cancelled = await world.Cancel().HandleAsync(new CancelSipatEventCommand(training.Id), CancellationToken.None);
        var back = await world.Reactivate().HandleAsync(new ReactivateSipatEventCommand(training.Id), CancellationToken.None);
        var published = await world.Publish().HandleAsync(new PublishSipatEventCommand(training.Id), CancellationToken.None);

        Assert.True(cancelled.IsSuccess);
        Assert.True(back.IsSuccess);
        Assert.Equal("sipat.training_after_access", published.Error.Code);
        Assert.Equal(ErrorKind.Conflict, published.Error.Kind);
        Assert.Equal(new[] { "sipat.cancelled", "sipat.reactivated" }, world.Audit.Records.Select(record => record.Action));
    }

    private static SipatEvent CreateEvent(TenantId tenantId)
    {
        var result = SipatEvent.Create(tenantId, "SIPAT", null, CurrentTime.AddDays(1), CurrentTime.AddDays(2), CurrentTime);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private static SipatEventDataRequest CreateRequest() =>
        new("SIPAT 2026", "Evento anual", CurrentTime.AddDays(1), CurrentTime.AddDays(2));

    /// <summary>The use cases over one company, one person and fakes that remember what was asked of them.</summary>
    private sealed class World(TenantId? tenantId, string role, CompanyReach? reach = null)
    {
        public FakeSipatEventStore Store { get; } = new();

        public FakeSipatEventAudiences Audiences { get; } = new();

        public FakeAuditTrail Audit { get; } = new();

        public FakeUnitOfWork UnitOfWork { get; } = new();

        /// <summary>The company's time of use; with no date, nothing ends or freezes.</summary>
        public CompanyAccess Term { get; set; } = CompanyAccess.Open;

        public CreateSipatEvent Create() =>
            new(Access(), Creation(), new AuditedChange(UnitOfWork, Audit), Lines(), Window(), new FakeTimeProvider(CurrentTime));

        public ListSipatEvents List() => new(Access(), Store);

        public GetSipatEvent Get() => new(Trainings());

        public UpdateSipatEvent Update() => new(Trainings());

        public PublishSipatEvent Publish() => new(Trainings());

        public CancelSipatEvent Cancel() => new(Trainings());

        public ReactivateSipatEvent Reactivate() => new(Trainings());

        private SipatEventAccess Access() => new(
            Reach(),
            new FakeTenantContext(tenantId));

        private SipatEventCreation Creation() => new(Store, Audiences, Reach());

        private FakeCompanyReach Reach() => reach is null ? new FakeCompanyReach(role) : new FakeCompanyReach(reach);

        private AuditLines Lines() => new(new FakeCurrentActor(), new FakeTenantContext(tenantId), new FakeTimeProvider(CurrentTime));

        private ManagedSipatEvents Trainings() => new(Access(), Store, new AuditedChange(UnitOfWork, Audit), Lines(), Window());

        private TrainingWindow Window() => new(new FixedAccess(Term), new FakeCurrentActor(), new FakeTimeProvider(CurrentTime));
    }

    private sealed class FixedAccess(CompanyAccess access) : ICompanyAccessReader
    {
        public Task<CompanyAccess> GetAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult(access);

        public Task<CompanyAccess> CurrentAsync(CancellationToken cancellationToken) => Task.FromResult(access);

        public Task<string> NameAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult("Empresa Boreal");
    }

    private sealed class FakeTenantContext(TenantId? tenantId) : ITenantContext
    {
        public TenantId? CurrentTenantId { get; } = tenantId;
    }

    private sealed class FakeCurrentActor : ICurrentActor
    {
        public string? UserId { get; } = "00000000-0000-0000-0000-000000000001";

        // the reach, not the role, says who manages trainings
        public bool IsInRole(string candidateRole) => false;
    }

    /// <summary>The trainings of the request's company, as the company filter leaves them.</summary>
    private sealed class FakeSipatEventStore : ISipatEventStore
    {
        public List<SipatEvent> Events { get; } = [];

        public List<SipatEvent> Saved { get; } = [];

        public IReadOnlyList<SipatEventTarget>? LastTargets { get; private set; }

        public bool Owned { get; set; } = true;

        public int Reads { get; private set; }

        public Task<Result<Done>> CheckOwnedAsync(TenantId tenantId, Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Owned
                ? Done.Success
                : Result<Done>.Failure(new DomainError("sipat.forbidden", "De outras unidades.", ErrorKind.Forbidden)));

        public Task AddAsync(SipatEvent sipatEvent, IReadOnlyList<SipatEventTarget> targets, CancellationToken cancellationToken)
        {
            LastTargets = targets;
            Events.Add(sipatEvent);
            return Task.CompletedTask;
        }

        public Task<SipatEvent?> FindAsync(Guid id, CancellationToken cancellationToken)
        {
            Reads++;
            return Task.FromResult(Events.SingleOrDefault(sipatEvent => sipatEvent.Id == id));
        }

        public Task HoldAsync(Guid id, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<Page<SipatEvent>> ListAsync(PageRequest page, CancellationToken cancellationToken)
        {
            Reads++;
            var ordered = Events.OrderBy(sipatEvent => sipatEvent.StartsAt).ThenBy(sipatEvent => sipatEvent.Id).ToArray();
            return Task.FromResult(page.Of(ordered.Skip(page.Offset).Take(page.Limit).ToArray(), ordered.Length));
        }

        public Task SaveAsync(SipatEvent sipatEvent, CancellationToken cancellationToken)
        {
            Saved.Add(sipatEvent);
            return Task.CompletedTask;
        }
    }

    /// <summary>The groups of the company: every group is accepted as it comes; with units, nothing said is refused.</summary>
    private sealed class FakeSipatEventAudiences : ISipatEventAudiences
    {
        public bool HasUnits { get; set; }

        public IReadOnlyList<SipatEventTarget> Tidy(IReadOnlyList<SipatEventTarget> targets) => targets.Distinct().ToArray();

        public Task<DomainError?> RefuseAsync(TenantId company, IReadOnlyList<SipatEventTarget> targets, CancellationToken cancellationToken) =>
            Task.FromResult<DomainError?>(null);

        public Task<Result<IReadOnlyList<SipatEventTarget>>> OfTrainingAsync(TenantId company, Guid trainingId, CancellationToken cancellationToken) =>
            Task.FromResult(Result<IReadOnlyList<SipatEventTarget>>.Success([]));

        public Task<bool> CompanyHasUnitsAsync(CancellationToken cancellationToken) => Task.FromResult(HasUnits);
    }

    private sealed class FakeAuditTrail : IAuditTrail
    {
        public List<AuditRecord> Records { get; } = [];

        public Task WriteAsync(AuditRecord record, CancellationToken cancellationToken)
        {
            Records.Add(record);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUnitOfWork : IApplicationUnitOfWork
    {
        public bool Committed { get; private set; }

        public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IApplicationTransaction>(new FakeTransaction(this));

        private sealed class FakeTransaction(FakeUnitOfWork owner) : IApplicationTransaction
        {
            public Task CommitAsync(CancellationToken cancellationToken)
            {
                owner.Committed = true;
                return Task.CompletedTask;
            }

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    private sealed class FakeTimeProvider(DateTimeOffset currentTime) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => currentTime;
    }
}
