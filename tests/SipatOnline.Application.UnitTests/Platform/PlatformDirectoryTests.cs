using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Application.UnitTests.Platform;

public sealed class PlatformDirectoryTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task Only_the_operation_outside_any_company_sees_the_lists()
    {
        var administrator = new PlatformDirectoryWorld(roles: PlatformRoles.ClientAdmin);
        var insideACompany = new PlatformDirectoryWorld(tenant: TenantId.New());
        Assert.Equal("Você não tem permissão para consultar clientes da plataforma.",
            (await administrator.Companies.HandleAsync(new ListPlatformCompaniesQuery(), None)).Error.Message);
        Assert.Equal(ErrorKind.Forbidden, (await insideACompany.Users.HandleAsync(new ListPlatformUsersQuery(null, null, null, 0, 50), None)).Error.Kind);
        Assert.True((await new PlatformDirectoryWorld().Companies.HandleAsync(new ListPlatformCompaniesQuery(), None)).IsSuccess);
    }

    [Fact]
    public async Task One_company_alone_is_only_for_the_operation_and_answers_when_it_is_off()
    {
        var company = Guid.NewGuid();
        var found = await new PlatformDirectoryWorld { CompanyActive = false }.Company.HandleAsync(new GetPlatformCompanyQuery(company), None);
        Assert.Equal((company, false), (found.Value.Id, found.Value.IsActive));

        var missing = await new PlatformDirectoryWorld { CompanyExists = false }.Company.HandleAsync(new GetPlatformCompanyQuery(company), None);
        Assert.Equal(PlatformDirectoryErrors.CompanyNotFound, missing.Error);
        foreach (var other in new[] { new PlatformDirectoryWorld(roles: PlatformRoles.ClientAdmin), new PlatformDirectoryWorld(tenant: new TenantId(company)) })
            Assert.Equal(PlatformDirectoryErrors.CannotSeeCompanies, (await other.Company.HandleAsync(new GetPlatformCompanyQuery(company), None)).Error);
    }

    [Fact]
    public async Task The_search_and_role_go_trimmed_and_blank_is_none()
    {
        var world = new PlatformDirectoryWorld();
        var page = await world.Users.HandleAsync(new ListPlatformUsersQuery(null, "  ana ", " participant ", 10, 20), None);
        Assert.True(page.IsSuccess);
        Assert.Equal(new PlatformUserSearch(null, "ana", "participant", new PageRequest(10, 20)), world.AskedUsers);
        await world.Users.HandleAsync(new ListPlatformUsersQuery(null, "  ", "", 0, 50), None);
        Assert.Equal(new PlatformUserSearch(null, null, null, new PageRequest(0, 50)), world.AskedUsers);
    }

    [Theory]
    [InlineData(-1, 50, null, null)]
    [InlineData(0, 0, null, null)]
    [InlineData(0, 101, null, null)]
    [InlineData(0, 50, "PlatformOperator", null)]
    [InlineData(0, 50, null, 129)]
    public async Task A_page_out_of_bounds_or_an_unknown_role_is_refused(int offset, int limit, string? role, int? searchLength)
    {
        var world = new PlatformDirectoryWorld();
        var result = await world.Users.HandleAsync(new ListPlatformUsersQuery(null, searchLength is { } n ? new string('a', n) : null, role, offset, limit), None);
        Assert.Equal("identity.platform_directory.users_page_invalid", result.Error.Code);
        Assert.Null(world.AskedUsers);
    }

    [Fact]
    public async Task A_company_that_does_not_exist_is_not_found()
    {
        var world = new PlatformDirectoryWorld { CompanyExists = false };
        var page = await world.Employees.HandleAsync(new ListPlatformEmployeesQuery(Guid.NewGuid(), PeopleScope.Everyone, null, false, 0, 50), None);
        var change = await world.Change.HandleAsync(new ChangePlatformEmployeesCommand(Guid.NewGuid(), [Guid.NewGuid()], false), None);
        Assert.Equal((ErrorKind.NotFound, ErrorKind.NotFound), (page.Error.Kind, change.Error.Kind));
        Assert.False(world.Committed);
    }

    [Fact]
    public async Task Changing_drops_empty_and_repeated_ids_and_writes_one_entry_each()
    {
        var world = new PlatformDirectoryWorld();
        var (tenant, ana, bia) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var result = await world.Change.HandleAsync(new ChangePlatformEmployeesCommand(tenant, [ana, Guid.Empty, bia, ana], true), None);
        Assert.Equal(new PlatformEmployeeStatusChange(2, 2), result.Value);
        Assert.Equal([ana, bia], world.AskedStatus!.Value.Ids);
        Assert.Equal(["identity.user.activated", "identity.user.activated"], world.Audit.Select(record => record.Action));
        Assert.All(world.Audit, record => Assert.Equal(("operador", new TenantId(tenant)), (record.ActorId, record.TenantId)));
        // everyone who came back is told to the live trainings at once
        Assert.Equal([new UserId(ana), new UserId(bia)], Assert.Single(world.Arrival.Told));
        Assert.True(world.Committed);
    }

    [Fact]
    public async Task More_than_five_hundred_or_none_is_refused()
    {
        var world = new PlatformDirectoryWorld();
        var many = await world.Change.HandleAsync(new ChangePlatformEmployeesCommand(Guid.NewGuid(), Enumerable.Range(0, 501).Select(_ => Guid.NewGuid()).ToArray(), false), None);
        var none = await world.Change.HandleAsync(new ChangePlatformEmployeesCommand(Guid.NewGuid(), [Guid.Empty], false), None);
        Assert.Equal("Escolha de 1 a 500 participantes de uma empresa válida.", many.Error.Message);
        Assert.Equal("identity.platform_directory.batch_invalid", none.Error.Code);
        Assert.Null(world.AskedStatus);
    }

    [Fact]
    public async Task A_refusal_of_the_company_changes_nobody_and_writes_nothing()
    {
        var world = new PlatformDirectoryWorld { LeavesNoAdministrator = true };
        var result = await world.Change.HandleAsync(new ChangePlatformEmployeesCommand(Guid.NewGuid(), [Guid.NewGuid()], false), None);
        Assert.Equal("identity.admin.last", result.Error.Code);
        Assert.Empty(world.Audit);
        Assert.False(world.Committed);
    }

    [Fact]
    public async Task Without_who_is_operating_nothing_changes()
    {
        var world = new PlatformDirectoryWorld(userId: " ");
        var result = await world.Change.HandleAsync(new ChangePlatformEmployeesCommand(Guid.NewGuid(), [Guid.NewGuid()], true), None);
        Assert.Equal("identity.platform_user.actor_required", result.Error.Code);
        Assert.Null(world.AskedStatus);
    }
}
