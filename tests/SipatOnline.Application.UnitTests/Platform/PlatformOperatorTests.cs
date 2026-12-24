using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Platform;

namespace SipatOnline.Application.UnitTests.Platform;

public sealed class PlatformOperatorTests
{
    private static readonly CancellationToken None = CancellationToken.None;
    private static readonly CreatePlatformOperatorCommand Someone = new(" ana.souza ", " Ana Souza ", "uma-senha");

    [Fact]
    public async Task Only_the_operation_outside_any_company_sees_and_creates_operators()
    {
        foreach (var world in new[] { new PlatformDirectoryWorld(roles: PlatformRoles.ClientAdmin), new PlatformDirectoryWorld(tenant: TenantId.New()) })
        {
            var store = new OperatorStore();
            Assert.Equal(ErrorKind.Forbidden, (await Creating(world, store).HandleAsync(Someone, None)).Error.Kind);
            Assert.Equal(ErrorKind.Forbidden,
                (await new ListPlatformOperators(new PlatformOperatorCheck(world, world), store).HandleAsync(new ListPlatformOperatorsQuery(), None)).Error.Kind);
            Assert.Empty(store.Accounts);
        }
    }

    [Fact]
    public async Task Creating_keeps_the_account_and_says_who_did_it()
    {
        var (world, store) = (new PlatformDirectoryWorld(), new OperatorStore());
        var created = await Creating(world, store).HandleAsync(Someone, None);
        Assert.Equal(("ana.souza", "Ana Souza"), (created.Value.LoginIdentifier, created.Value.DisplayName));
        var entry = Assert.Single(world.Audit);
        Assert.Equal(("operador", "identity.platform_operator.created", created.Value.Id.ToString("D")), (entry.ActorId, entry.Action, entry.SubjectId));
        Assert.Null(entry.TenantId);
        Assert.True(world.Committed);
    }

    [Fact]
    public async Task A_refused_account_leaves_nothing_behind()
    {
        var (world, store) = (new PlatformDirectoryWorld(), new OperatorStore { Refusal = PlatformOperatorErrors.DuplicateLogin });
        Assert.Equal(PlatformOperatorErrors.DuplicateLogin, (await Creating(world, store).HandleAsync(Someone, None)).Error);
        Assert.False((await Creating(world, store).HandleAsync(Someone with { InitialPassword = "" }, None)).IsSuccess);
        Assert.Empty(world.Audit);
        Assert.False(world.Committed);
    }

    private static CreatePlatformOperator Creating(PlatformDirectoryWorld world, OperatorStore store) =>
        new(new PlatformOperatorCheck(world, world), store, new AuditedChange(world, world), new AuditLines(world, world, TimeProvider.System), TimeProvider.System);

    private sealed class OperatorStore : IPlatformOperatorStore
    {
        public List<PlatformOperator> Accounts { get; } = [];
        public DomainError? Refusal { get; init; }

        public Task<IReadOnlyList<PlatformOperator>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<PlatformOperator>>(Accounts);

        public Task<Result<PlatformOperator>> AddAsync(PlatformOperator account, string initialPassword, CancellationToken cancellationToken)
        {
            if (Refusal is { } refusal) return Task.FromResult(Result<PlatformOperator>.Failure(refusal));
            Accounts.Add(account);
            return Task.FromResult(Result<PlatformOperator>.Success(account));
        }
    }
}
