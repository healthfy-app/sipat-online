using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Sessions;

public sealed class SessionUseCaseTests
{
    private const string Host = "donima.sipatonline.com";
    private static readonly TenantId Company = new(Guid.Parse("10000000-0000-0000-0000-000000000001"));
    private static readonly TenantId OtherCompany = new(Guid.Parse("20000000-0000-0000-0000-000000000002"));

    [Fact]
    public async Task SignIn_opens_the_session_with_the_password_of_the_company_s_account()
    {
        var world = new World { PasswordOpens = true };

        var result = await CompanySignIn(world).HandleAsync(new SignInCommand(Host, "Mat-001", "senha"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal((Host, "Mat-001"), world.Throttled);
        Assert.Equal((Company, "Mat-001", "senha"), world.SignedInWith);
        Assert.False(world.AskedWaiting);
    }

    [Fact]
    public async Task SignIn_stops_before_the_password_when_the_login_used_its_tries()
    {
        var world = new World { TriesLeft = false, PasswordOpens = true, Waiting = true };

        var result = await CompanySignIn(world).HandleAsync(new SignInCommand(Host, "Mat-001", "senha"), CancellationToken.None);

        Assert.Equal(IdentityErrors.TooManySignIns, result.Error);
        Assert.Equal(ErrorKind.TooManyRequests, result.Error.Kind);
        Assert.Null(world.SignedInWith);
        Assert.False(world.AskedWaiting);
    }

    [Fact]
    public async Task SignIn_that_fails_only_says_that_it_failed()
    {
        var world = new World();

        var result = await CompanySignIn(world).HandleAsync(new SignInCommand(Host, "Mat-001", "errada"), CancellationToken.None);

        Assert.Equal(IdentityErrors.SignInRefused, result.Error);
        Assert.Equal(ErrorKind.Unauthorized, result.Error.Kind);
        Assert.True(world.AskedWaiting);
    }

    [Fact]
    public async Task SignIn_tells_a_waiting_signup_only_after_the_password_did_not_open()
    {
        var world = new World { Waiting = true };

        var result = await CompanySignIn(world).HandleAsync(new SignInCommand(Host, "Mat-001", "senha"), CancellationToken.None);

        Assert.Equal(IdentityErrors.SignupWaiting, result.Error);
        Assert.Equal(ErrorKind.Forbidden, result.Error.Kind);
        Assert.NotNull(world.SignedInWith);
    }

    [Theory]
    [InlineData(false, "Mat-001", "senha")]
    [InlineData(true, " ", "senha")]
    [InlineData(true, null, "senha")]
    [InlineData(true, "Mat-001", "")]
    [InlineData(true, "Mat-001", null)]
    public async Task SignIn_without_a_company_or_a_field_never_tries_the_password(bool inCompany, string? login, string? password)
    {
        var world = new World { RequestCompany = inCompany ? Company : null, PasswordOpens = true };

        var result = await CompanySignIn(world).HandleAsync(new SignInCommand(Host, login, password), CancellationToken.None);

        Assert.Equal(IdentityErrors.SignInRefused, result.Error);
        Assert.Null(world.SignedInWith);
    }

    [Fact]
    public async Task An_operator_signs_in_with_the_password_of_the_operation()
    {
        var world = new World { RequestCompany = null, PasswordOpens = true };

        var result = await new SignInOperator(world, world)
            .HandleAsync(new SignInOperatorCommand(Host, "platform-operator", "senha"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal((Host, "platform-operator"), world.Throttled);
        Assert.Equal(("platform-operator", "senha"), world.OperatorSignedInWith);
    }

    [Fact]
    public async Task An_operator_has_the_same_tries_a_minute_as_any_login()
    {
        var world = new World { RequestCompany = null, TriesLeft = false, PasswordOpens = true };

        var result = await new SignInOperator(world, world)
            .HandleAsync(new SignInOperatorCommand(Host, "platform-operator", "senha"), CancellationToken.None);

        Assert.Equal(IdentityErrors.TooManySignIns, result.Error);
        Assert.Null(world.OperatorSignedInWith);
    }

    [Fact]
    public async Task An_operator_sign_in_that_fails_only_says_that_it_failed()
    {
        var world = new World { RequestCompany = null };

        var result = await new SignInOperator(world, world)
            .HandleAsync(new SignInOperatorCommand(Host, "platform-operator", "errada"), CancellationToken.None);

        Assert.Equal(IdentityErrors.SignInRefused, result.Error);
        Assert.NotNull(world.OperatorSignedInWith);
    }

    [Theory]
    [InlineData(" ", "senha")]
    [InlineData(null, "senha")]
    [InlineData("platform-operator", "")]
    [InlineData("platform-operator", null)]
    public async Task An_operator_sign_in_without_a_field_never_tries_the_password(string? login, string? password)
    {
        var world = new World { RequestCompany = null, PasswordOpens = true };

        var result = await new SignInOperator(world, world)
            .HandleAsync(new SignInOperatorCommand(Host, login, password), CancellationToken.None);

        Assert.Equal(IdentityErrors.SignInRefused, result.Error);
        Assert.Null(world.OperatorSignedInWith);
    }

    [Theory]
    [InlineData(PlatformRoles.Participant)]
    [InlineData(PlatformRoles.ClientAdmin)]
    public async Task The_session_of_a_closed_company_opens_and_says_its_last_day(string role)
    {
        var world = World.SignedIn(Account(Company, role), role);

        var session = await CompanySession(world, new DateOnly(2027, 1, 15)).HandleAsync(new GetSessionQuery(), CancellationToken.None);

        Assert.True(session.IsSuccess);
        Assert.Equal(new DateOnly(2027, 1, 15), session.Value.ClosedUntil);
    }

    [Fact]
    public async Task The_session_on_the_last_open_day_says_nothing_of_closing()
    {
        var world = World.SignedIn(Account(Company, PlatformRoles.Participant), PlatformRoles.Participant);

        var session = await CompanySession(world, new DateOnly(2027, 1, 16)).HandleAsync(new GetSessionQuery(), CancellationToken.None);

        Assert.True(session.IsSuccess);
        Assert.Null(session.Value.ClosedUntil);
    }

    [Fact]
    public async Task The_session_of_an_administrator_reaches_the_whole_company()
    {
        var world = World.SignedIn(Account(Company, PlatformRoles.ClientAdmin, PlatformRoles.Participant), PlatformRoles.ClientAdmin);

        var session = await CompanySession(world).HandleAsync(new GetSessionQuery(), CancellationToken.None);

        Assert.True(session.IsSuccess);
        Assert.Equal(CompanyLevel.Administrator, session.Value.Reach.Level);
        Assert.Empty(session.Value.Coordinates);
        Assert.Null(world.UnitsAskedFor);
        Assert.True(session.Value.Learns);
        Assert.Equal(World.VideoOrigin, session.Value.VideoStorageOrigin);
        Assert.Equal(new[] { PlatformRoles.ClientAdmin, PlatformRoles.Participant }, session.Value.Roles);
        Assert.Equal((world.Account!.Id, world.Account.LoginIdentifier, world.Account.DisplayName),
            (session.Value.Id, session.Value.LoginIdentifier, session.Value.DisplayName));
        Assert.False(world.Refreshed);
    }

    [Fact]
    public async Task The_session_of_a_coordinator_reaches_their_units()
    {
        var unit = new CoordinatedUnit(Guid.NewGuid(), "Fábrica");
        var world = World.SignedIn(Account(Company, PlatformRoles.Participant), PlatformRoles.Participant, PlatformRoles.Coordinator);
        world.Units = [unit];

        var session = await CompanySession(world).HandleAsync(new GetSessionQuery(), CancellationToken.None);

        Assert.Equal(CompanyLevel.Coordinator, session.Value.Reach.Level);
        Assert.Equal(new[] { unit }, session.Value.Coordinates);
        Assert.Equal((Company, world.Account!.Id), world.UnitsAskedFor);
        Assert.False(world.Refreshed);
    }

    [Fact]
    public async Task A_level_given_since_the_sign_in_is_written_to_the_session_at_once()
    {
        var world = World.SignedIn(Account(Company, PlatformRoles.ClientAdmin), PlatformRoles.Participant);

        var session = await CompanySession(world).HandleAsync(new GetSessionQuery(), CancellationToken.None);

        Assert.Equal(CompanyLevel.Administrator, session.Value.Reach.Level);
        Assert.True(world.Refreshed);
    }

    [Fact]
    public async Task A_level_taken_since_the_sign_in_is_written_to_the_session_at_once()
    {
        var world = World.SignedIn(Account(Company, PlatformRoles.Participant), PlatformRoles.Participant, PlatformRoles.Coordinator);

        var session = await CompanySession(world).HandleAsync(new GetSessionQuery(), CancellationToken.None);

        Assert.Equal(CompanyLevel.Collaborator, session.Value.Reach.Level);
        Assert.True(world.Refreshed);
    }

    [Theory]
    [InlineData("no one signed in")]
    [InlineData("the account is gone")]
    [InlineData("the account stopped")]
    [InlineData("the account is of another company")]
    [InlineData("the account is of no company")]
    [InlineData("the request is of no company")]
    public async Task A_session_that_no_longer_holds_in_the_company_is_none(string why)
    {
        var world = why switch
        {
            "no one signed in" => new World(),
            "the account is gone" => new World { UserId = Guid.NewGuid().ToString("D") },
            "the account stopped" => World.SignedIn(Account(Company, PlatformRoles.ClientAdmin) with { IsActive = false }),
            "the account is of another company" => World.SignedIn(Account(OtherCompany, PlatformRoles.ClientAdmin)),
            "the account is of no company" => World.SignedIn(Account(null, PlatformRoles.PlatformOperator)),
            _ => World.SignedIn(Account(Company, PlatformRoles.ClientAdmin)) with { RequestCompany = null },
        };

        var session = await CompanySession(world).HandleAsync(new GetSessionQuery(), CancellationToken.None);

        Assert.Equal(IdentityErrors.NotSignedIn, session.Error);
        Assert.Equal(ErrorKind.Unauthorized, session.Error.Kind);
        Assert.False(world.Refreshed);
    }

    [Fact]
    public async Task The_session_of_an_operator_reaches_every_company_and_learns_nothing()
    {
        var world = World.SignedIn(Account(null, PlatformRoles.PlatformOperator, PlatformRoles.Participant));
        world.RequestCompany = null;

        var session = await new GetOperatorSession(world, world, world).HandleAsync(new GetOperatorSessionQuery(), CancellationToken.None);

        Assert.True(session.IsSuccess);
        Assert.Equal(CompanyLevel.Operation, session.Value.Reach.Level);
        Assert.Empty(session.Value.Coordinates);
        Assert.False(session.Value.Learns);
        Assert.Equal(new[] { PlatformRoles.PlatformOperator }, session.Value.Roles);
        Assert.Equal(World.VideoOrigin, session.Value.VideoStorageOrigin);
    }

    [Theory]
    [InlineData("no one signed in")]
    [InlineData("the account is gone")]
    [InlineData("the account stopped")]
    [InlineData("the account is of a company")]
    [InlineData("the account does not operate")]
    public async Task A_session_that_is_not_of_an_operator_is_none(string why)
    {
        var world = why switch
        {
            "no one signed in" => new World(),
            "the account is gone" => new World { UserId = Guid.NewGuid().ToString("D") },
            "the account stopped" => World.SignedIn(Account(null, PlatformRoles.PlatformOperator) with { IsActive = false }),
            "the account is of a company" => World.SignedIn(Account(Company, PlatformRoles.PlatformOperator)),
            _ => World.SignedIn(Account(null, PlatformRoles.Participant)),
        };

        var session = await new GetOperatorSession(world, world, world).HandleAsync(new GetOperatorSessionQuery(), CancellationToken.None);

        Assert.Equal(IdentityErrors.NotSignedIn, session.Error);
    }

    [Fact]
    public async Task Signing_out_closes_the_session()
    {
        var world = new World();

        var result = await new SignOut(world).HandleAsync(new SignOutCommand(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(world.SignedOut);
    }

    private static SignIn CompanySignIn(World world) => new(new UserAccess(world, world, world), world, world, world);

    private static GetSession CompanySession(World world, DateOnly? until = null) => new(world, world, world, world, world, new ClosedTerm(new Term(until), new Day()));

    private static SessionAccount Account(TenantId? company, params string[] roles) =>
        new(Guid.NewGuid(), "Mat-001", "Ana Souza", company?.Value, IsActive: true, roles);

    /// <summary>The ports of the sessions over one request: who signed in, the cookie they carry and what the store holds.</summary>
    private sealed record World : IUserSignInService, ILoginThrottle, IPendingSignups, IVideoStorageOrigin, ISessionQueries,
        ITenantContext, ICurrentActor, ICompanyReach
    {
        public const string VideoOrigin = "https://videos.example.com";

        public TenantId? RequestCompany { get; set; } = Company;
        public bool TriesLeft { get; init; } = true;
        public bool PasswordOpens { get; init; }
        public bool Waiting { get; init; }
        public SessionAccount? Account { get; init; }
        public string? UserId { get; init; }
        public IReadOnlyList<string> CookieRoles { get; init; } = [];
        public IReadOnlyList<CoordinatedUnit> Units { get; set; } = [];

        public (string Host, string? Login)? Throttled { get; private set; }
        public (TenantId Company, string Login, string Password)? SignedInWith { get; private set; }
        public (string Login, string Password)? OperatorSignedInWith { get; private set; }
        public bool AskedWaiting { get; private set; }
        public (TenantId Company, Guid UserId)? UnitsAskedFor { get; private set; }
        public bool Refreshed { get; private set; }
        public bool SignedOut { get; private set; }

        public TenantId? CurrentTenantId => RequestCompany;
        public string? Origin => VideoOrigin;

        public static World SignedIn(SessionAccount account, params string[] cookieRoles) =>
            new() { Account = account, UserId = account.Id.ToString("D"), CookieRoles = cookieRoles };

        public bool IsInRole(string role) => CookieRoles.Contains(role);

        public ValueTask<CompanyReach> CurrentAsync(CancellationToken cancellationToken) => ValueTask.FromResult(CompanyReach.Collaborator);

        public Task<bool> TryAcquireAsync(string host, string? loginIdentifier, CancellationToken cancellationToken)
        {
            Throttled = (host, loginIdentifier);
            return Task.FromResult(TriesLeft);
        }

        public Task<bool> SignInAsync(TenantId tenantId, string loginIdentifier, string password, CancellationToken cancellationToken)
        {
            SignedInWith = (tenantId, loginIdentifier, password);
            return Task.FromResult(PasswordOpens);
        }

        public Task<bool> SignInOperatorAsync(string loginIdentifier, string password, CancellationToken cancellationToken)
        {
            OperatorSignedInWith = (loginIdentifier, password);
            return Task.FromResult(PasswordOpens);
        }

        public Task RefreshAsync(CancellationToken cancellationToken)
        {
            Refreshed = true;
            return Task.CompletedTask;
        }

        public Task SignOutAsync(CancellationToken cancellationToken)
        {
            SignedOut = true;
            return Task.CompletedTask;
        }

        public Task<bool> IsWaitingAsync(string? loginIdentifier, string? password, CancellationToken cancellationToken)
        {
            AskedWaiting = true;
            return Task.FromResult(Waiting);
        }

        public Task<SessionAccount?> AccountAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Account?.Id == userId ? Account : null);

        public Task<SessionAccount?> AccountAsync(TenantId tenantId, string loginIdentifier, CancellationToken cancellationToken) =>
            Task.FromResult(Account?.TenantId == tenantId.Value && Account.LoginIdentifier == loginIdentifier ? Account : null);

        public Task<IReadOnlyList<CoordinatedUnit>> UnitsAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken)
        {
            UnitsAskedFor = (tenantId, userId);
            return Task.FromResult(Units);
        }
    }

    /// <summary>The term of the company of these logins: none, unless the test gives its last open day.</summary>
    private sealed class Term(DateOnly? until) : ICompanyAccessReader
    {
        public Task<CompanyAccess> GetAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult(new CompanyAccess(until));
        public Task<CompanyAccess> CurrentAsync(CancellationToken cancellationToken) => Task.FromResult(new CompanyAccess(until));
        public Task<string> NameAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult("Empresa Boreal");
    }

    /// <summary>16/01/2027 at 00:30 in Brasília.</summary>
    private sealed class Day : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2027, 1, 16, 3, 30, 0, TimeSpan.Zero);
    }
}
