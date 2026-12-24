using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Team;

namespace SipatOnline.Application.UnitTests.Sessions;

/// <summary>
/// What the session of a company says: the level and reach of the person, the last open day and when it no longer
/// holds.
/// </summary>
public sealed class CompanySessionTests : SessionScene
{
    private static readonly TenantId OtherCompany = new(Guid.Parse("20000000-0000-0000-0000-000000000002"));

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

    private static GetSession CompanySession(World world, DateOnly? until = null) => new(world, world, world, world, world, new ClosedTerm(new Term(until), new Day()));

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
