using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Application.UnitTests.Signup;

/// <summary>
/// What the desk and the login page show of the links and the door, to the company, to a coordinator and to the
/// operation.
/// </summary>
public sealed class SignupDeskViewTests : SignupLinkCases
{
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
    public async Task Who_took_the_places_of_a_link_is_told_only_to_the_administration()
    {
        var unit = Guid.NewGuid();
        var everything = ListAsked.Of(null, null, null, null, null);
        var administrator = new LinkWorld(CompanyReach.Administrator);
        var link = administrator.AddLink(unit);
        administrator.WaitingPeople.AddRange([(unit, link.Id), (null, link.Id), (unit, null)]);
        var coordinator = new LinkWorld(CompanyReach.Coordinator([unit]));
        var theirs = coordinator.AddLink(unit);

        Assert.Equal(2, (await administrator.ByLink.HandleAsync(new ListSignupLinkPeopleQuery(link.Id, everything), None)).Value.TotalCount);
        // a link of another company is as if it did not exist
        Assert.Equal(SignupLinkErrors.NotFound.Code, (await administrator.ByLink.HandleAsync(new ListSignupLinkPeopleQuery(theirs.Id, everything), None)).Error.Code);
        Assert.Equal("identity.company_administrator_only", (await coordinator.ByLink.HandleAsync(new ListSignupLinkPeopleQuery(theirs.Id, everything), None)).Error.Code);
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
