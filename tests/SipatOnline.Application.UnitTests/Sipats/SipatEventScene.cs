using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Sipats.Application.Window;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Application.UnitTests.Sipats;

/// <summary>
/// The training use cases over a store, audiences, audit and clock kept in memory.
/// </summary>
public abstract class SipatEventScene
{
    protected static readonly DateTimeOffset CurrentTime = new(2026, 10, 21, 12, 0, 0, TimeSpan.Zero);

    protected static SipatEvent CreateEvent(TenantId tenantId)
    {
        var result = SipatEvent.Create(tenantId, new SipatEventData("SIPAT", null, CurrentTime.AddDays(1), CurrentTime.AddDays(2)), CurrentTime);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    protected static SipatEventDataRequest CreateRequest() =>
        new("SIPAT 2026", "Evento anual", CurrentTime.AddDays(1), CurrentTime.AddDays(2));

    /// <summary>The use cases over one company, one person and fakes that remember what was asked of them.</summary>
    protected sealed class World(TenantId? tenantId, string role, CompanyReach? reach = null)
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

    protected sealed class FixedAccess(CompanyAccess access) : ICompanyAccessReader
    {
        public Task<CompanyAccess> GetAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult(access);

        public Task<CompanyAccess> CurrentAsync(CancellationToken cancellationToken) => Task.FromResult(access);

        public Task<string> NameAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult("Empresa Boreal");
    }

    protected sealed class FakeTenantContext(TenantId? tenantId) : ITenantContext
    {
        public TenantId? CurrentTenantId { get; } = tenantId;
    }

    protected sealed class FakeCurrentActor : ICurrentActor
    {
        public string? UserId { get; } = "00000000-0000-0000-0000-000000000001";

        // the reach, not the role, says who manages trainings
        public bool IsInRole(string candidateRole) => false;
    }

    /// <summary>The trainings of the request's company, as the company filter leaves them.</summary>
    protected sealed class FakeSipatEventStore : ISipatEventStore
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
    protected sealed class FakeSipatEventAudiences : ISipatEventAudiences
    {
        public bool HasUnits { get; set; }

        public IReadOnlyList<SipatEventTarget> Tidy(IReadOnlyList<SipatEventTarget> targets) => targets.Distinct().ToArray();

        public Task<DomainError?> RefuseAsync(TenantId company, IReadOnlyList<SipatEventTarget> targets, CancellationToken cancellationToken) =>
            Task.FromResult<DomainError?>(null);

        public Task<Result<IReadOnlyList<SipatEventTarget>>> OfTrainingAsync(TenantId company, Guid trainingId, CancellationToken cancellationToken) =>
            Task.FromResult(Result<IReadOnlyList<SipatEventTarget>>.Success([]));

        public Task<bool> CompanyHasUnitsAsync(CancellationToken cancellationToken) => Task.FromResult(HasUnits);
    }

    protected sealed class FakeAuditTrail : IAuditTrail
    {
        public List<AuditRecord> Records { get; } = [];

        public void Queue(AuditRecord record) => Records.Add(record);

        public Task KeepAsync(AuditRecord record, CancellationToken cancellationToken)
        {
            Queue(record);
            return Task.CompletedTask;
        }
    }

    protected sealed class FakeUnitOfWork : IApplicationUnitOfWork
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

    protected sealed class FakeTimeProvider(DateTimeOffset currentTime) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => currentTime;
    }
}
