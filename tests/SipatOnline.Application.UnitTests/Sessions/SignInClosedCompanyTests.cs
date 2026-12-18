using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Sessions;

/// <summary>
/// The login of a closed company: only the right password hears that the SIPAT is over, so nobody learns whether a login
/// exists, and only an administrator keeps the session.
/// </summary>
public sealed class SignInClosedCompanyTests
{
    private const string Host = "aurora.sipatonline.com";
    private static readonly TenantId Aurora = new(Guid.Parse("30000000-0000-0000-0000-000000000003"));
    private static readonly DateOnly LastDay = new(2027, 1, 15);

    // 16/01/2027 at 00:30 in Brasília: the day after the last one
    private static readonly DateTimeOffset DayAfter = new(2027, 1, 16, 3, 30, 0, TimeSpan.Zero);

    [Fact]
    public async Task Wrong_password_hears_the_usual_refusal()
    {
        var world = new World { PasswordOpens = false, Roles = [PlatformRoles.Participant] };

        var result = await world.SignIn().HandleAsync(new SignInCommand(Host, "Mat-001", "errada"), CancellationToken.None);

        Assert.Equal(IdentityErrors.SignInRefused, result.Error);
        Assert.False(world.SignedOut);
    }

    [Theory]
    [InlineData(PlatformRoles.Participant)]
    [InlineData(PlatformRoles.Coordinator)]
    public async Task Collaborator_with_right_password_hears_the_company_is_closed_and_no_session_stays_open(string role)
    {
        var world = new World { PasswordOpens = true, Roles = [PlatformRoles.Participant, role] };

        var result = await world.SignIn().HandleAsync(new SignInCommand(Host, "Mat-001", "senha"), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("sipat.company_closed", result.Error.Code);
        Assert.Equal("A SIPAT da Empresa Aurora terminou em 15/01/2027.", result.Error.Message);
        Assert.Equal(ErrorKind.Forbidden, result.Error.Kind);
        Assert.True(world.SignedOut);
        Assert.Equal((Aurora, "Mat-001"), world.RolesAskedFor);
    }

    [Fact]
    public async Task Administrator_signs_in()
    {
        var world = new World { PasswordOpens = true, Roles = [PlatformRoles.ClientAdmin, PlatformRoles.Participant] };

        var result = await world.SignIn().HandleAsync(new SignInCommand(Host, "admin", "senha"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(world.SignedOut);
    }

    [Fact]
    public async Task The_last_day_is_still_open()
    {
        var world = new World { PasswordOpens = true, Roles = [PlatformRoles.Participant], Now = new DateTimeOffset(2027, 1, 16, 2, 59, 0, TimeSpan.Zero) };

        var result = await world.SignIn().HandleAsync(new SignInCommand(Host, "Mat-001", "senha"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(world.SignedOut);
        Assert.Null(world.RolesAskedFor);
    }

    [Fact]
    public async Task A_company_without_term_never_asks_for_the_roles()
    {
        var world = new World { PasswordOpens = true, Roles = [PlatformRoles.Participant], Until = null };

        var result = await world.SignIn().HandleAsync(new SignInCommand(Host, "Mat-001", "senha"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(world.RolesAskedFor);
    }

    /// <summary>The ports of one login at Aurora, whose last day was <see cref="LastDay"/>.</summary>
    private sealed class World : TimeProvider, IUserSignInService, ILoginThrottle, IPendingSignups, ISessionQueries, ICompanyAccessReader,
        ITenantContext, ICurrentActor, ICompanyReach
    {
        public bool PasswordOpens { get; init; }
        public IReadOnlyList<string> Roles { get; init; } = [];
        public DateOnly? Until { get; init; } = LastDay;
        public DateTimeOffset Now { get; init; } = DayAfter;

        public bool SignedOut { get; private set; }
        public (TenantId Company, string Login)? RolesAskedFor { get; private set; }

        public SignIn SignIn() => new(new UserAccess(this, this, this), this, this, this, new ClosedCompanyLogin(this, this, this));

        public override DateTimeOffset GetUtcNow() => Now;

        public TenantId? CurrentTenantId => Aurora;
        public string? UserId => null;
        public bool IsInRole(string role) => false;
        ValueTask<CompanyReach> ICompanyReach.CurrentAsync(CancellationToken cancellationToken) => ValueTask.FromResult(CompanyReach.Collaborator);

        public Task<bool> TryAcquireAsync(string host, string? loginIdentifier, CancellationToken cancellationToken) => Task.FromResult(true);
        public Task<bool> SignInAsync(TenantId tenantId, string loginIdentifier, string password, CancellationToken cancellationToken) => Task.FromResult(PasswordOpens);
        public Task<bool> SignInOperatorAsync(string loginIdentifier, string password, CancellationToken cancellationToken) => Task.FromResult(false);
        public Task RefreshAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task SignOutAsync(CancellationToken cancellationToken)
        {
            SignedOut = true;
            return Task.CompletedTask;
        }

        public Task<bool> IsWaitingAsync(string? loginIdentifier, string? password, CancellationToken cancellationToken) => Task.FromResult(false);

        public Task<SessionAccount?> AccountAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult<SessionAccount?>(null);

        public Task<SessionAccount?> AccountAsync(TenantId tenantId, string loginIdentifier, CancellationToken cancellationToken)
        {
            RolesAskedFor = (tenantId, loginIdentifier);
            return Task.FromResult<SessionAccount?>(new SessionAccount(Guid.NewGuid(), loginIdentifier, "Ana Souza", tenantId.Value, true, Roles));
        }

        public Task<IReadOnlyList<CoordinatedUnit>> UnitsAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CoordinatedUnit>>([]);

        public Task<CompanyAccess> GetAsync(Guid tenantId, CancellationToken cancellationToken) =>
            Task.FromResult(tenantId == Aurora.Value && Until is { } until ? new CompanyAccess(until) : CompanyAccess.Open);

        Task<CompanyAccess> ICompanyAccessReader.CurrentAsync(CancellationToken cancellationToken) => GetAsync(Aurora.Value, cancellationToken);

        public Task<string> NameAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult("Empresa Aurora");
    }
}
