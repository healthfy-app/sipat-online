using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Application.UnitTests.Signup;

public sealed class SignupLinkTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task A_new_link_gets_a_drawn_key_its_creator_and_a_line_in_the_history()
    {
        var world = new LinkWorld(CompanyReach.Administrator);

        var result = await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings(name: "  Obra   Norte ")), None);

        Assert.True(result.IsSuccess);
        var saved = Assert.Single(world.Links.Values);
        Assert.Equal("Obra Norte", saved.Name);
        Assert.Equal(world.Me, saved.CreatedBy);
        Assert.Equal("sealed:" + world.Open(saved.KeySealed), saved.KeySealed);
        Assert.Equal(SignupKey.Hash(SignupKey.Normalize(world.Open(saved.KeySealed))!), saved.KeyHash);
        Assert.Equal(SignupKey.Shown(world.Open(saved.KeySealed)!), result.Value.Key);
        Assert.Equal("open", result.Value.State);
        var record = Assert.Single(world.Audit);
        Assert.Equal(("signup.link.created", "signup_link", saved.Id.ToString("D"), world.Me.ToString()), (record.Action, record.SubjectType, record.SubjectId, record.ActorId));
    }

    [Fact]
    public async Task The_fifty_first_link_is_refused()
    {
        var world = new LinkWorld(CompanyReach.Administrator);
        for (var i = 0; i < world.Limits.Links; i++) world.AddLink();

        var result = await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings()), None);

        Assert.Equal("signup.link.too_many", result.Error.Code);
        Assert.Contains("até 50 links", result.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Whoever_administers_nothing_is_refused_as_before()
    {
        var world = new LinkWorld(CompanyReach.Collaborator);

        var result = await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings()), None);

        Assert.Equal(("identity.users.change_forbidden", ErrorKind.Forbidden), (result.Error.Code, result.Error.Kind));
        Assert.Empty(world.Links);
    }

    [Fact]
    public async Task A_coordinator_makes_links_only_of_their_unit_and_only_ones_somebody_decides()
    {
        var unit = Guid.NewGuid();
        var world = new LinkWorld(CompanyReach.Coordinator([unit]));
        world.ActiveUnits.Add(unit);

        Assert.Equal("signup.link.unit_not_yours", (await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings()), None)).Error.Code);
        Assert.Equal("signup.link.unit_not_yours", (await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings(unit: Guid.NewGuid())), None)).Error.Code);
        foreach (var settings in new[] { LinkWorld.Settings(unit: unit, instant: true), LinkWorld.Settings(unit: unit, rosterOnly: true), LinkWorld.Settings(unit: unit, direct: true) })
        {
            var refused = await world.Create.HandleAsync(new CreateSignupLinkCommand(settings), None);
            Assert.Equal(("signup.administrator_only", ErrorKind.Forbidden), (refused.Error.Code, refused.Error.Kind));
        }

        Assert.True((await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings(unit: unit)), None)).IsSuccess);
    }

    [Theory]
    [InlineData(" ", 100, 30, "signup.link.name")]
    [InlineData("12345678901234567890123456789012345678901234567890123456789012345678901234567890X", 100, 30, "signup.link.name")]
    [InlineData("Obra", 0, 30, "signup.link.places")]
    [InlineData("Obra", 20_001, 30, "signup.link.places")]
    [InlineData("Obra", 100, 0, "signup.link.expires")]
    [InlineData("Obra", 100, 367, "signup.link.expires")]
    public async Task A_link_needs_a_name_places_and_a_date_within_a_year(string name, int places, int days, string code)
    {
        var world = new LinkWorld(CompanyReach.Administrator);

        var result = await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings(name: name, places: places, expires: LinkWorld.Now.AddDays(days))), None);

        Assert.Equal(code, result.Error.Code);
        Assert.Empty(world.Links);
    }

    [Fact]
    public async Task The_limits_themselves_are_accepted()
    {
        var world = new LinkWorld(CompanyReach.Administrator);

        var result = await world.Create.HandleAsync(new CreateSignupLinkCommand(
            LinkWorld.Settings(name: new string('a', 80), places: 20_000, expires: LinkWorld.Now.AddDays(366))), None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task A_place_must_be_of_the_company_and_a_sector_of_its_unit()
    {
        var world = new LinkWorld(CompanyReach.Administrator);
        var (unit, sector) = (Guid.NewGuid(), Guid.NewGuid());
        world.ActiveUnits.Add(unit);

        Assert.Equal(SignupLinkErrors.UnknownUnit, (await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings(unit: Guid.NewGuid())), None)).Error);
        Assert.Equal("signup.link.sector", (await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings(sector: sector)), None)).Error.Code);
        Assert.Equal("signup.link.sector", (await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings(unit: unit, sector: sector)), None)).Error.Code);
        world.UnitSectors.Add((unit, sector));
        Assert.True((await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings(unit: unit, sector: sector)), None)).IsSuccess);
    }

    [Fact]
    public async Task The_HR_list_needs_the_registration_and_who_comes_in_directly_always_writes_it()
    {
        var world = new LinkWorld(CompanyReach.Administrator);

        Assert.Equal(SignupLinkErrors.Fields, (await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings(email: "maybe")), None)).Error);
        Assert.Equal(SignupLinkErrors.RosterNeedsLogin, (await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings(rosterOnly: true, registration: "optional")), None)).Error);
        Assert.Equal(SignupLinkErrors.RosterNeedsLogin, (await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings(instant: true, registration: "none")), None)).Error);

        var direct = await world.Create.HandleAsync(new CreateSignupLinkCommand(LinkWorld.Settings(direct: true, instant: true, rosterOnly: true, registration: "none")), None);

        var saved = Assert.Single(world.Links.Values);
        Assert.Equal((SignupGate.Direct, false, SignupField.Required), (saved.Gate, saved.Instant, saved.Registration));
        Assert.True(direct.Value.Direct);
    }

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

    [Fact]
    public async Task The_desk_shows_each_link_as_it_stands()
    {
        var world = new LinkWorld(CompanyReach.Administrator);
        var open = world.AddLink();
        var closed = world.AddLink() with { IsOpen = false };
        var expired = world.AddLink() with { ExpiresAt = LinkWorld.Now };
        var full = world.AddLink() with { UsedCount = 100 };
        var guarded = world.AddLink(misses: SignupGuard.MissLimit(100));
        var lost = world.AddLink() with { KeySealed = "lost:x" };
        foreach (var link in new[] { closed, expired, full, lost }) world.Links[link.Id] = link;

        var desk = (await world.Desk.HandleAsync(new GetSignupDeskQuery(), None)).Value;

        var byId = desk.Links.ToDictionary(link => link.Id);
        Assert.Equal(["open", "closed", "expired", "full"], new[] { open, closed, expired, full }.Select(link => byId[link.Id].State));
        Assert.True(byId[guarded.Id].Guarded);
        Assert.False(byId[open.Id].Guarded);
        Assert.Null(byId[lost.Id].Key);
        Assert.Equal(SignupKey.Shown("ABCD1234"), byId[open.Id].Key);
    }

    [Fact]
    public async Task The_whole_company_sees_the_list_the_people_and_the_door()
    {
        var world = new LinkWorld(CompanyReach.Administrator);
        var link = world.AddLink();
        world.WaitingPeople.AddRange([(null, link.Id), (Guid.NewGuid(), link.Id), (null, null)]);
        world.Roster = new SignupRosterCount(10, 4);
        world.PeopleCount = 77;

        var desk = (await world.Desk.HandleAsync(new GetSignupDeskQuery(), None)).Value;

        Assert.Equal(("Obra Boa", "/logo.png"), (desk.CompanyName, desk.LogoReference));
        Assert.Equal(("obra", "#123456", 3, 10, 4, 77, (int?)300), (desk.CompanyKey, desk.PrimaryColor, desk.Waiting, desk.RosterTotal, desk.RosterClaimed, desk.People, desk.MaxPeople));
        Assert.Equal(2, Assert.Single(desk.Links).Waiting);
        Assert.NotNull(desk.Door);
        Assert.Null(desk.Door.Id);
        Assert.True(desk.Door.IsOpen);
    }

    [Fact]
    public async Task A_coordinator_sees_only_their_links_and_who_waits_in_their_units()
    {
        var unit = Guid.NewGuid();
        var world = new LinkWorld(CompanyReach.Coordinator([unit]));
        var theirs = world.AddLink(unit);
        world.AddLink(Guid.NewGuid());
        world.AddLink(unit, instant: true);
        world.WaitingPeople.AddRange([(unit, theirs.Id), (unit, null), (Guid.NewGuid(), theirs.Id), (null, theirs.Id)]);
        world.Roster = new SignupRosterCount(10, 4);

        var desk = (await world.Desk.HandleAsync(new GetSignupDeskQuery(), None)).Value;

        Assert.Equal(theirs.Id, Assert.Single(desk.Links).Id);
        Assert.Equal(1, desk.Links[0].Waiting);
        Assert.Equal((2, 0, 0, 0, (int?)null), (desk.Waiting, desk.RosterTotal, desk.RosterClaimed, desk.People, desk.MaxPeople));
        Assert.Null(desk.Door);
    }

    [Fact]
    public async Task Only_the_operation_changes_the_door_and_the_company_sees_how_it_is()
    {
        var closed = new ChangeSignupDoorCommand(new SignupDoorSettings(false, false, true, "required", "none", "none", "none"));
        var coordinator = new LinkWorld(CompanyReach.Coordinator([Guid.NewGuid()]));
        var administrator = new LinkWorld(CompanyReach.Administrator);

        Assert.Equal("identity.company_administrator_only", (await coordinator.Door.HandleAsync(closed, None)).Error.Code);
        Assert.Equal(SignupLinkErrors.DoorOfTheOperation, (await administrator.Door.HandleAsync(closed, None)).Error);
        Assert.Null(coordinator.StoredDoor);
        Assert.Null(administrator.StoredDoor);
        Assert.Empty(administrator.Audit);
        Assert.True((await administrator.Desk.HandleAsync(new GetSignupDeskQuery(), None)).Value.Door!.IsOpen);
    }

    [Fact]
    public async Task The_door_is_told_what_to_ask_and_says_when_its_line_is_full()
    {
        var world = new LinkWorld(CompanyReach.Operation);

        Assert.Equal(SignupLinkErrors.Fields, (await world.Door.HandleAsync(new ChangeSignupDoorCommand(new SignupDoorSettings(true, false, true, "x", "none", "none", "none")), None)).Error);
        Assert.Equal(SignupLinkErrors.RosterNeedsLogin,
            (await world.Door.HandleAsync(new ChangeSignupDoorCommand(new SignupDoorSettings(true, true, true, "optional", "none", "none", "none")), None)).Error);
        Assert.Null(world.StoredDoor);

        var door = await world.Door.HandleAsync(new ChangeSignupDoorCommand(new SignupDoorSettings(false, true, false, "required", "optional", "none", "required")), None);
        world.WaitingPeople.AddRange(Enumerable.Repeat(((Guid?)null, (Guid?)world.StoredDoor!.Id), SignupDoor.WaitingLimit(300)));
        var full = await world.Door.HandleAsync(new ChangeSignupDoorCommand(new SignupDoorSettings(true, false, false, "required", "optional", "none", "required", Direct: true)), None);

        Assert.Equal((false, true, false, "optional", "required", false), (door.Value.IsOpen, door.Value.RosterOnly, door.Value.AskPlace, door.Value.Email, door.Value.Picture, door.Value.Full));
        Assert.Equal((SignupGate.Direct, true), (world.StoredDoor.Gate, full.Value.Full));
        Assert.Equal(["signup.door.changed", "signup.door.changed"], world.Audit.Select(record => record.Action));
        Assert.Equal(world.StoredDoor.Id.ToString("D"), world.Audit[0].SubjectId);
    }
}
