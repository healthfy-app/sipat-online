using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Platform;

/// <summary>The operation making an account in a company, from its own address.</summary>
public sealed class ProvisionPlatformUserTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly string Operator = Guid.NewGuid().ToString("D");
    private readonly FakeNewAccounts accounts = new();
    private readonly FakeArrival arrival = new();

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
        // the trainings already live reach whoever the operation makes, as they reach whoever the company does
        Assert.Equal([made.Value.Id], Assert.Single(arrival.Told).Select(user => user.Value));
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
        await RefusedAsync(PlatformDirectoryErrors.ActorRequired, new("operador"));
        await RefusedAsync(PlatformUserErrors.CompanyNotFound, new(Operator) { CompanyExists = false });
        await RefusedAsync(PlatformUserErrors.CompanyInactive, new(Operator) { CompanyActive = false });
    }

    [Fact]
    public async Task A_role_that_does_not_exist_is_refused_before_making_anything()
    {
        var made = await MakeAsync(new PlatformDirectoryWorld(Operator), "Diretor");

        Assert.Equal(IdentityErrors.RoleInvalid, made.Error);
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
        Assert.Empty(arrival.Told);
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
        var provisioning = new AccountProvisioning(accounts, arrival, new AuditedChange(world, world), new AuditLines(world, world, clock), clock);
        return new ProvisionPlatformUser(new PlatformOperatorCheck(world, world), world, provisioning)
            .HandleAsync(new ProvisionPlatformUserCommand(Company, new ProvisionUserRequest("MAT-1", "Ana Silva", "a senha", role)), default);
    }
}
