using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Application.UnitTests.Platform;

/// <summary>The operation making an account in a company, from its own address.</summary>
public sealed class ProvisionPlatformUserTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly string Operator = Guid.NewGuid().ToString("D");
    private readonly Accounts accounts = new();

    [Fact]
    public async Task Makes_a_collaborator_and_tells_which_company_they_are_of()
    {
        var world = new PlatformDirectoryWorld(Operator);

        var made = await MakeAsync(world, PlatformRoles.Participant);

        Assert.Equal(
            (Company, "acme", "Acme", "MAT-1", "Ana Silva", true),
            (made.Value.TenantId, made.Value.TenantKey, made.Value.TenantName, made.Value.LoginIdentifier, made.Value.DisplayName, made.Value.IsActive));
        Assert.Equal([PlatformRoles.Participant], made.Value.Roles);
        Assert.Equal("a senha", accounts.Password);
        var record = Assert.Single(world.Audit);
        Assert.Equal(("identity.platform_user.provisioned", Operator, new TenantId(Company)), (record.Action, record.ActorId, record.TenantId));
        Assert.True(world.Committed);
    }

    [Fact]
    public async Task An_administrator_leaves_a_second_line_in_the_history()
    {
        var world = new PlatformDirectoryWorld(Operator);

        await MakeAsync(world, PlatformRoles.ClientAdmin);

        Assert.Equal(["identity.platform_user.provisioned", UserAuditActions.LevelGiven], world.Audit.Select(record => record.Action));
    }

    [Fact]
    public async Task Refuses_before_making_anything()
    {
        await RefusedAsync(PlatformUserErrors.Forbidden, new(Operator, null, PlatformRoles.ClientAdmin));
        await RefusedAsync(PlatformUserErrors.Forbidden, new(Operator, new TenantId(Company)));
        await RefusedAsync(PlatformUserErrors.ActorRequired, new("operador"));
        await RefusedAsync(PlatformUserErrors.CompanyNotFound, new(Operator) { CompanyExists = false });
        await RefusedAsync(PlatformUserErrors.CompanyInactive, new(Operator) { CompanyActive = false });
    }

    [Fact]
    public async Task A_role_that_does_not_exist_is_refused_by_the_check_of_the_request()
    {
        var made = await MakeAsync(new PlatformDirectoryWorld(Operator), "Diretor");

        Assert.Equal("O perfil informado não é válido.", made.Error.Message);
        Assert.Null(accounts.Password);
    }

    [Fact]
    public async Task An_account_the_store_refuses_leaves_no_history()
    {
        var world = new PlatformDirectoryWorld(Operator);
        accounts.Refusal = IdentityErrors.DuplicateLogin;

        var made = await MakeAsync(world, PlatformRoles.Participant);

        Assert.Equal(IdentityErrors.DuplicateLogin, made.Error);
        Assert.Empty(world.Audit);
        Assert.False(world.Committed);
    }

    private async Task RefusedAsync(DomainError refusal, PlatformDirectoryWorld world)
    {
        var made = await MakeAsync(world, PlatformRoles.Participant);

        Assert.Equal(refusal, made.Error);
        Assert.Null(accounts.Password);
        Assert.Empty(world.Audit);
    }

    private Task<Result<PlatformUserSummary>> MakeAsync(PlatformDirectoryWorld world, string role)
    {
        var clock = new FixedClock(new DateTimeOffset(2027, 2, 1, 12, 0, 0, TimeSpan.Zero));
        var journal = new UserJournal(world, world, world, world, clock);
        return new ProvisionPlatformUser(new PlatformOperatorCheck(world, world), new ProvisionUserRequestValidator(), world, accounts, journal, clock)
            .HandleAsync(new ProvisionPlatformUserCommand(Company, new ProvisionUserRequest("MAT-1", "Ana Silva", "a senha", role)), default);
    }

    /// <summary>Makes the account asked for, or refuses it.</summary>
    private sealed class Accounts : IUserAccountStore
    {
        public string? Password { get; private set; }

        public DomainError? Refusal { get; set; }

        public Task<Result<User>> CreateAsync(User user, string initialPassword, string role, CancellationToken cancellationToken)
        {
            Password = initialPassword;
            return Task.FromResult(Refusal is { } refusal ? Result<User>.Failure(refusal) : Result<User>.Success(user));
        }

        public Task<User?> FindAsync(TenantId tenantId, UserId userId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<UserAccountPage> ListAsync(TenantId tenantId, int offset, int limit, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<UserAccountPage> ListParticipantsAsync(TenantId tenantId, int offset, int limit, PeopleScope scope, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Result<User>> UpdateAsync(User user, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<AccountStanding?> StandingAsync(TenantId tenantId, UserId userId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
