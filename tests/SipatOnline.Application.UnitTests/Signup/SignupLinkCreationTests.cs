using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Application.UnitTests.Signup;

/// <summary>
/// Making a signup link: its drawn key, its limits, who may make it and where it may point.
/// </summary>
public sealed class SignupLinkCreationTests : SignupLinkCases
{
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
}
