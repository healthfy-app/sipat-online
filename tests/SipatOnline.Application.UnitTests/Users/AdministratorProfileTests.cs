using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>
/// Making a person administrator, and that the last one stays.
/// </summary>
public sealed class AdministratorProfileTests : CompanyAccountScene
{
    [Fact]
    public async Task Only_the_operation_makes_an_administrator()
    {
        var world = new World(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator);

        var result = await world.Promote.HandleAsync(new PromoteToAdministratorCommand(person), CancellationToken.None);

        Assert.Equal("identity.role.assignment_forbidden", result.Error.Code);
        Assert.Equal(ErrorKind.Forbidden, result.Error.Kind);
        Assert.Empty(world.Accounts.Given);
    }

    [Fact]
    public async Task An_inactive_person_is_not_made_administrator()
    {
        var world = new World(CompanyReach.Operation);
        var person = world.Add(CompanyLevel.Collaborator, isActive: false);

        var result = await world.Promote.HandleAsync(new PromoteToAdministratorCommand(person), CancellationToken.None);

        Assert.Equal("identity.admin.inactive", result.Error.Code);
        Assert.Equal(ErrorKind.Conflict, result.Error.Kind);
        Assert.Empty(world.Accounts.Given);
    }

    [Fact]
    public async Task Whoever_becomes_administrator_stops_coordinating()
    {
        var world = new World(CompanyReach.Operation);
        var person = world.Add(CompanyLevel.Coordinator);
        world.Coordination.Links.Add(new CoordinationLink(person, Unit));

        var result = await world.Promote.HandleAsync(new PromoteToAdministratorCommand(person), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([new CoordinationLink(person, Unit)], world.Coordination.Taken);
        Assert.Equal([person], world.Accounts.Given);
        Assert.Equal(
            [(UserAuditActions.LevelGiven, $"{person:D}"), (UserAuditActions.CoordinationRemoved, $"{person:D}:{Unit:D}")],
            world.Audit.Select(record => (record.Action, record.SubjectId)));
        Assert.True(world.Committed);
    }

    [Fact]
    public async Task The_last_administrator_stays()
    {
        var world = new World(CompanyReach.Operation) { OthersAdminister = false };
        var administrator = world.Add(CompanyLevel.Administrator);

        var result = await world.Remove.HandleAsync(new RemoveAdministratorCommand(administrator), CancellationToken.None);

        Assert.Equal("identity.admin.last", result.Error.Code);
        Assert.Equal(ErrorKind.Conflict, result.Error.Kind);
        Assert.Empty(world.Accounts.Taken);
        Assert.False(world.Committed);
    }
}
