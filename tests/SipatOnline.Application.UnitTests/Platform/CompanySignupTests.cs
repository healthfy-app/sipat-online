using SipatOnline.Application.UnitTests.Signup;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Platform;

/// <summary>The operation turns the signup of a company's login page off and on.</summary>
public sealed class CompanySignupTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task It_turns_the_door_off_and_on_and_writes_each_change_once()
    {
        var operation = new PlatformDirectoryWorld();
        var company = new LinkWorld(CompanyReach.Administrator);

        Assert.True((await ChangeAsync(operation, company, true)).IsSuccess);
        Assert.Empty(operation.Audit);

        Assert.True((await ChangeAsync(operation, company, false)).IsSuccess);
        await ChangeAsync(operation, company, false);
        Assert.False(company.StoredDoor!.IsOpen);

        Assert.True((await ChangeAsync(operation, company, true)).IsSuccess);
        Assert.True(company.StoredDoor.IsOpen);
        Assert.Equal(["signup.door.closed_by_operation", "signup.door.opened_by_operation"], operation.Audit.Select(record => record.Action));
        Assert.All(operation.Audit, record => Assert.Equal(company.CurrentTenantId, record.TenantId));
    }

    [Fact]
    public async Task Only_the_operation_changes_it_and_only_for_a_company_that_exists()
    {
        var company = new LinkWorld(CompanyReach.Administrator);

        Assert.Equal(ErrorKind.Forbidden, (await ChangeAsync(new PlatformDirectoryWorld(roles: PlatformRoles.ClientAdmin), company, false)).Error.Kind);
        Assert.Equal(ErrorKind.Forbidden, (await ChangeAsync(new PlatformDirectoryWorld(tenant: TenantId.New()), company, false)).Error.Kind);
        Assert.Equal(ErrorKind.NotFound, (await ChangeAsync(new PlatformDirectoryWorld { CompanyExists = false }, company, false)).Error.Kind);
        Assert.Null(company.StoredDoor);
    }

    private static Task<Result<Done>> ChangeAsync(PlatformDirectoryWorld operation, LinkWorld company, bool enabled)
    {
        var clock = new FixedClock(LinkWorld.Now);
        return new ChangeCompanySignup(new PlatformOperatorCheck(operation, operation), operation, company, new AuditedChange(company, operation),
            new AuditLines(operation, operation, clock), clock).HandleAsync(new ChangeCompanySignupCommand(company.Tenant.Value, enabled), None);
    }
}
