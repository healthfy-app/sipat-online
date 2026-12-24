using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Users;
using static SipatOnline.Application.UnitTests.Signup.SignupWorld;

namespace SipatOnline.Application.UnitTests.Signup;

/// <summary>What the public side answers without saving: the form a link asks, the state of a request, whether the login page offers a signup, and who waits.</summary>
public sealed class SignupLookupTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task A_link_shows_what_its_form_asks()
    {
        var world = new SignupWorld();
        var unit = new SignupUnit(Guid.NewGuid(), "Obra Norte", [new SignupPlace(Guid.NewGuid(), "Elétrica")]);
        world.Units.Add(unit);
        world.Link = world.Link with { AskPlace = true, Email = SignupField.Optional, Phone = SignupField.Required, Gate = SignupGate.RosterOnly };

        var opening = (await world.Open.HandleAsync(new OpenSignupQuery(Key, false), None)).Value;

        Assert.Equal(("Damare", (SignupPlace?)null, (SignupPlace?)null), (opening.Company, opening.Unit, opening.Sector));
        Assert.Equal(unit, Assert.Single(opening.Units));
        Assert.Equal(("required", "optional", "required", "none", true), (opening.Registration, opening.Email, opening.Phone, opening.Picture, opening.RosterOnly));
    }

    [Fact]
    public async Task A_link_of_one_sector_offers_its_unit_without_the_sectors()
    {
        var world = new SignupWorld();
        var sector = new SignupPlace(Guid.NewGuid(), "Elétrica");
        var unit = new SignupUnit(Guid.NewGuid(), "Obra Norte", [sector]);
        world.Units.AddRange([unit, new SignupUnit(Guid.NewGuid(), "Obra Sul", [])]);
        world.Sectors[sector.Id] = sector;
        world.Link = world.Link with { AskPlace = true, UnitId = unit.Id, SectorId = sector.Id };

        var opening = (await world.Open.HandleAsync(new OpenSignupQuery(Key, false), None)).Value;

        Assert.Equal((new SignupPlace(unit.Id, "Obra Norte"), sector), (opening.Unit, opening.Sector));
        Assert.Empty(Assert.Single(opening.Units).Sectors);
    }

    [Fact]
    public async Task By_a_link_whose_unit_was_put_away_the_person_says_theirs()
    {
        var world = new SignupWorld();
        var unit = new SignupUnit(Guid.NewGuid(), "Obra Sul", [new SignupPlace(Guid.NewGuid(), "Elétrica")]);
        world.Units.Add(unit);
        world.Link = world.Link with { AskPlace = true, UnitId = Guid.NewGuid(), SectorId = Guid.NewGuid() };

        var opening = (await world.Open.HandleAsync(new OpenSignupQuery(Key, false), None)).Value;
        await world.RegisterAsync(Form(unitId: unit.Id, sectorId: unit.Sectors[0].Id));

        Assert.Equal(((SignupPlace?)null, (SignupPlace?)null, unit), (opening.Unit, opening.Sector, Assert.Single(opening.Units)));
        var waiting = Assert.Single(world.Saved).Waiting!;
        Assert.Equal((unit.Id, unit.Sectors[0].Id), (waiting.UnitId, waiting.SectorId));
    }

    [Fact]
    public async Task A_link_that_does_not_ask_the_place_offers_no_units()
    {
        var world = new SignupWorld();
        world.Units.Add(new SignupUnit(Guid.NewGuid(), "Obra Norte", []));

        var opening = (await world.Open.HandleAsync(new OpenSignupQuery(Key, false), None)).Value;

        Assert.Empty(opening.Units);
    }

    [Fact]
    public async Task The_form_of_a_closed_login_page_does_not_open()
    {
        var world = new SignupWorld();
        world.Door = world.Door with { IsOpen = false };

        var result = await world.Open.HandleAsync(new OpenSignupQuery(null, true), None);

        Assert.Equal(SignupErrors.DoorClosed, result.Error);
    }

    [Fact]
    public async Task A_waiting_request_shows_who_and_where()
    {
        var world = new SignupWorld();
        var (unit, sector) = (Guid.NewGuid(), Guid.NewGuid());
        world.PlaceNames[unit] = "Obra Norte";
        world.PlaceNames[sector] = "Elétrica";
        world.Requests[ReceiptHash] = new SignupRequestFacts(SignupStatus.Pending, null, "4521", "Maria Souza", unit, sector);

        var receipt = (await world.Status.HandleAsync(new GetSignupStatusQuery(Receipt), None)).Value;

        Assert.Equal(new SignupReceipt(SignupReceipt.Pending, "4521", "Maria Souza", "Obra Norte", "Elétrica"), receipt);
    }

    [Fact]
    public async Task A_request_let_in_shows_the_account_as_it_is_now()
    {
        var world = new SignupWorld();
        var (user, unit) = (Guid.NewGuid(), Guid.NewGuid());
        world.PlaceNames[unit] = "Obra Sul";
        world.Accounts[user] = new SignupAccountFacts("maria.souza", "Maria A. Souza", unit, null);
        world.Requests[ReceiptHash] = new SignupRequestFacts(SignupStatus.Approved, user, "", "", null, null);

        var receipt = (await world.Status.HandleAsync(new GetSignupStatusQuery(Receipt), None)).Value;

        Assert.Equal(new SignupReceipt(SignupReceipt.Approved, "maria.souza", "Maria A. Souza", "Obra Sul"), receipt);
    }

    [Theory]
    [InlineData(SignupStatus.Approved)]
    [InlineData(SignupStatus.Refused)]
    public async Task A_request_refused_or_whose_account_was_taken_away_reads_as_refused(SignupStatus status)
    {
        var world = new SignupWorld();
        world.Requests[ReceiptHash] = new SignupRequestFacts(status, Guid.NewGuid(), "", "", null, null);

        var receipt = (await world.Status.HandleAsync(new GetSignupStatusQuery(Receipt), None)).Value;

        Assert.Equal(new SignupReceipt(SignupReceipt.Refused), receipt);
    }

    [Theory]
    [InlineData(Receipt)]
    [InlineData("curto")]
    [InlineData(null)]
    public async Task A_receipt_of_nobody_here_is_not_found(string? receipt)
    {
        var result = await new SignupWorld().Status.HandleAsync(new GetSignupStatusQuery(receipt), None);

        Assert.Equal((SignupErrors.ReceiptUnknown, ErrorKind.NotFound), (result.Error, result.Error.Kind));
    }

    [Fact]
    public async Task Outside_a_company_the_login_page_offers_no_signup()
    {
        var world = new SignupWorld { InACompany = false, Offered = new SignupAvailability(true, true) };

        var offered = (await world.Availability.HandleAsync(new GetSignupAvailabilityQuery(), None)).Value;

        Assert.Equal(new SignupAvailability(false, false), offered);
        Assert.False(offered.Available);
    }

    [Fact]
    public async Task At_a_company_the_login_page_offers_what_the_company_has_open()
    {
        var world = new SignupWorld { Offered = new SignupAvailability(false, true) };

        var offered = (await world.Availability.HandleAsync(new GetSignupAvailabilityQuery(), None)).Value;

        Assert.Equal(new SignupAvailability(false, true), offered);
        Assert.True(offered.Available);
    }

    [Fact]
    public async Task Who_waits_is_told_so_only_with_the_right_password()
    {
        var world = new SignupWorld();
        world.Waiting.Add((Normalized("4521"), "4521", "hash:" + Password));

        Assert.True(await world.Pending.IsWaitingAsync("4521", Password, None));
        Assert.False(await world.Pending.IsWaitingAsync("4521", "Errada123", None));
        Assert.False(await world.Pending.IsWaitingAsync("9999", Password, None));
        Assert.False(await world.Pending.IsWaitingAsync("4521", new string('x', PasswordLength.Maximum + 1), None));
        Assert.False(await world.Pending.IsWaitingAsync("4521", "", None));
    }

    [Fact]
    public async Task Outside_a_company_nobody_is_waiting()
    {
        var world = new SignupWorld { InACompany = false };
        world.Waiting.Add((Normalized("4521"), "4521", "hash:" + Password));

        Assert.False(await world.Pending.IsWaitingAsync("4521", Password, None));
    }
}
