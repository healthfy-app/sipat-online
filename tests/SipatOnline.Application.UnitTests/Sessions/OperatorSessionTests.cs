using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Sessions;

namespace SipatOnline.Application.UnitTests.Sessions;

/// <summary>
/// The session of an operator, and signing out.
/// </summary>
public sealed class OperatorSessionTests : SessionScene
{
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
}
