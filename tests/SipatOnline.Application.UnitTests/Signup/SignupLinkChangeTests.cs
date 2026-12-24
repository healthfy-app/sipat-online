using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Application.UnitTests.Signup;

/// <summary>
/// Changing and removing a link that exists: its key, its wrong guesses and what a coordinator finds.
/// </summary>
public sealed class SignupLinkChangeTests : SignupLinkCases
{
    [Fact]
    public async Task A_link_past_its_date_can_still_be_closed_or_renamed()
    {
        var world = new LinkWorld(CompanyReach.Administrator);
        var link = world.AddLink();
        world.Links[link.Id] = link with { ExpiresAt = LinkWorld.Now.AddDays(-2) };

        var result = await world.Change.HandleAsync(new ChangeSignupLinkCommand(link.Id, LinkWorld.Settings(name: "Fechado", expires: LinkWorld.Now.AddDays(-2))), None);

        Assert.True(result.IsSuccess);
        Assert.Equal("expired", result.Value.State);
        Assert.Equal("signup.link.changed", Assert.Single(world.Audit).Action);
    }

    [Fact]
    public async Task A_link_whose_unit_was_put_away_can_still_be_closed_or_renamed()
    {
        var world = new LinkWorld(CompanyReach.Administrator);
        var link = world.AddLink(unit: Guid.NewGuid());

        var renamed = await world.Change.HandleAsync(new ChangeSignupLinkCommand(link.Id, LinkWorld.Settings(name: "Encerrado", unit: link.UnitId)), None);
        var moved = await world.Change.HandleAsync(new ChangeSignupLinkCommand(link.Id, LinkWorld.Settings(unit: Guid.NewGuid())), None);

        Assert.True(renamed.IsSuccess);
        Assert.Equal(SignupLinkErrors.UnknownUnit, moved.Error);
    }

    [Fact]
    public async Task A_coordinator_does_not_find_the_links_that_let_people_in_by_themselves()
    {
        var unit = Guid.NewGuid();
        var world = new LinkWorld(CompanyReach.Coordinator([unit]));
        var instant = world.AddLink(unit, instant: true);
        var roster = world.AddLink(unit, SignupGate.RosterOnly);
        var other = world.AddLink(Guid.NewGuid());
        var theirs = world.AddLink(unit);

        foreach (var id in new[] { instant.Id, roster.Id, other.Id, Guid.NewGuid() })
        {
            var refused = await world.Trust.HandleAsync(new TrustSignupLinkCommand(id), None);
            Assert.Equal((SignupLinkErrors.NotFound, ErrorKind.NotFound), (refused.Error, refused.Error.Kind));
        }

        Assert.True((await world.Trust.HandleAsync(new TrustSignupLinkCommand(theirs.Id), None)).IsSuccess);
    }

    [Fact]
    public async Task Trusting_a_link_forgets_its_wrong_guesses()
    {
        var world = new LinkWorld(CompanyReach.Administrator);
        var link = world.AddLink(misses: 40);

        var result = await world.Trust.HandleAsync(new TrustSignupLinkCommand(link.Id), None);

        Assert.Equal(0, world.Links[link.Id].Misses);
        Assert.False(result.Value.Guarded);
        Assert.Equal("signup.link.trusted", Assert.Single(world.Audit).Action);
    }

    [Fact]
    public async Task A_written_key_must_be_valid_and_free()
    {
        var world = new LinkWorld(CompanyReach.Administrator);
        var link = world.AddLink(misses: 9);
        world.KeysElsewhere.Add(SignupKey.Hash(SignupKey.Normalize("obra-norte")!));

        Assert.Equal(SignupLinkErrors.KeyInvalid, (await world.Rekey.HandleAsync(new ChangeSignupLinkKeyCommand(link.Id, "ab"), None)).Error);
        Assert.Equal(SignupLinkErrors.KeyTaken, (await world.Rekey.HandleAsync(new ChangeSignupLinkKeyCommand(link.Id, "obra-norte"), None)).Error);
        Assert.Empty(world.Audit);

        var result = await world.Rekey.HandleAsync(new ChangeSignupLinkKeyCommand(link.Id, "obra-sul"), None);

        Assert.True(result.IsSuccess);
        Assert.Equal(SignupKey.Hash(SignupKey.Normalize("obra-sul")!), world.Links[link.Id].KeyHash);
        Assert.Equal(0, world.Links[link.Id].Misses);
        Assert.Equal("signup.link.key_changed", Assert.Single(world.Audit).Action);
    }

    [Fact]
    public async Task A_key_taken_at_the_same_moment_changes_nothing()
    {
        var world = new LinkWorld(CompanyReach.Administrator);
        var link = world.AddLink();
        world.KeyRace = true;

        var result = await world.Rekey.HandleAsync(new ChangeSignupLinkKeyCommand(link.Id, null), None);

        Assert.Equal(SignupLinkErrors.KeyTaken, result.Error);
        Assert.Equal(link, world.Links[link.Id]);
        Assert.Empty(world.Audit);
    }

    [Fact]
    public async Task Without_a_key_written_a_new_one_is_drawn()
    {
        var world = new LinkWorld(CompanyReach.Administrator);
        var link = world.AddLink();

        var result = await world.Rekey.HandleAsync(new ChangeSignupLinkKeyCommand(link.Id, "  "), None);

        Assert.NotEqual(link.KeyHash, world.Links[link.Id].KeyHash);
        Assert.NotNull(result.Value.Key);
    }

    [Fact]
    public async Task A_removed_link_leaves_a_line_in_the_history()
    {
        var world = new LinkWorld(CompanyReach.Administrator);
        var link = world.AddLink();

        var result = await world.Remove.HandleAsync(new RemoveSignupLinkCommand(link.Id), None);

        Assert.True(result.IsSuccess);
        Assert.Empty(world.Links);
        Assert.Equal(("signup.link.removed", link.Id.ToString("D")), (Assert.Single(world.Audit).Action, world.Audit[0].SubjectId));
    }
}
