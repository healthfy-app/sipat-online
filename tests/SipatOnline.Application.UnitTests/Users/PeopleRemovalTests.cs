using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>
/// Taking people out of a company: who stays with a reason, whom a coordinator reaches and the limit at a time.
/// </summary>
public sealed class PeopleRemovalTests : CompanyAccountScene
{
    [Fact]
    public async Task Taking_people_out_keeps_whoever_is_above_with_the_reason()
    {
        var world = new World(CompanyReach.Administrator);
        var me = world.Add(CompanyLevel.Administrator, id: world.Me);
        var other = world.Add(CompanyLevel.Administrator);
        var collaborator = world.Add(CompanyLevel.Collaborator);

        var result = await world.Delete.HandleAsync(
            new DeleteUsersCommand([me, other, collaborator, Guid.NewGuid()]),
            CancellationToken.None);

        Assert.Equal(1, result.Value.Deleted);
        Assert.Equal(
            [(me, IdentityErrors.KeptOwnAccount), (other, IdentityErrors.KeptAdministrator)],
            result.Value.Kept.Select(kept => (kept.Id, kept.Reason)));
        Assert.Equal([collaborator], world.Accounts.Deactivated);
        Assert.Equal(UserAuditActions.Deleted, Assert.Single(world.Audit).Action);
        Assert.True(world.Committed);
    }

    [Fact]
    public async Task A_coordinator_takes_out_only_the_collaborators_of_their_units()
    {
        var world = new World(CompanyReach.Coordinator([Unit]));
        var mine = world.Add(CompanyLevel.Collaborator, unit: Unit);
        var otherCoordinator = world.Add(CompanyLevel.Coordinator, unit: Unit);
        var elsewhere = world.Add(CompanyLevel.Collaborator, unit: Guid.NewGuid());

        var result = await world.Delete.HandleAsync(
            new DeleteUsersCommand([mine, otherCoordinator, elsewhere]),
            CancellationToken.None);

        Assert.Equal([mine], world.Accounts.Deactivated);
        Assert.Equal(IdentityErrors.KeptCoordinator, Assert.Single(result.Value.Kept, kept => kept.Id == otherCoordinator).Reason);
        Assert.DoesNotContain(result.Value.Kept, kept => kept.Id == elsewhere);
    }

    [Fact]
    public async Task Nobody_takes_out_more_people_than_the_limit()
    {
        var world = new World(CompanyReach.Administrator);

        var result = await world.Delete.HandleAsync(
            new DeleteUsersCommand(Enumerable.Range(0, DeleteUsers.MaximumDeletion + 1).Select(_ => Guid.NewGuid()).ToArray()),
            CancellationToken.None);

        Assert.Equal("identity.users.deletion_size", result.Error.Code);
        Assert.False(world.Locked);
    }
}
