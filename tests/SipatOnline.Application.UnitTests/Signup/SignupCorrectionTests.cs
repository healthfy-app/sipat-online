using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Desk;

namespace SipatOnline.Application.UnitTests.Signup;

public sealed class SignupCorrectionTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task A_new_registration_becomes_the_login()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        var ana = world.Add("Ana Lima", login: "ana.lima", generated: true);

        var result = await world.Correct.HandleAsync(new CorrectSignupCommand(ana.Id, "  ana   lima ", "7788", null, null), None);

        Assert.True(result.IsSuccess);
        var corrected = world.Find(ana.Id);
        Assert.Equal(("7788", "7788", false), (corrected.Registration, corrected.Login, corrected.LoginGenerated));
        Assert.Equal("signup.request.corrected", Assert.Single(world.Audit).Action);
    }

    [Fact]
    public async Task Without_a_registration_the_login_is_made_from_the_name()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        world.Logins.Taken.Add("ANA.LIMA");
        var ana = world.Add("Ana Lima", "100");

        await world.Correct.HandleAsync(new CorrectSignupCommand(ana.Id, "Ana Lima", null, null, null), None);

        var corrected = world.Find(ana.Id);
        Assert.Equal((null, "ANA.LIMA2", true), (corrected.Registration, corrected.NormalizedLogin, corrected.LoginGenerated));
    }

    [Fact]
    public async Task A_registration_of_someone_else_is_refused()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        world.People.Add(new SignupKnownPerson("Outro", "x", "555", null));
        var ana = world.Add("Ana Lima", "100");
        var bia = world.Add("Bia Reis", "200");

        Assert.Equal(SignupDeskErrors.RegistrationTaken, (await world.Correct.HandleAsync(new CorrectSignupCommand(ana.Id, "Ana Lima", "555", null, null), None)).Error);
        Assert.Equal(SignupDeskErrors.RegistrationTaken, (await world.Correct.HandleAsync(new CorrectSignupCommand(ana.Id, "Ana Lima", "200", null, null), None)).Error);
        world.SaveConflicts = true;
        Assert.Equal(SignupDeskErrors.RegistrationTaken, (await world.Correct.HandleAsync(new CorrectSignupCommand(bia.Id, "Bia Reis", "900", null, null), None)).Error);
        Assert.Equal(("100", "200"), (world.Find(ana.Id).Registration, world.Find(bia.Id).Registration));
        Assert.Empty(world.Audit);
    }

    [Fact]
    public async Task A_decided_request_or_a_bad_name_is_refused()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        var ana = world.Add("Ana Lima", "100");

        var decided = await world.Correct.HandleAsync(new CorrectSignupCommand(Guid.NewGuid(), "Ana", "1", null, null), None);
        Assert.Equal((SignupDeskErrors.Decided, ErrorKind.NotFound), (decided.Error, decided.Error.Kind));
        Assert.Equal(SignupDeskErrors.Name, (await world.Correct.HandleAsync(new CorrectSignupCommand(ana.Id, "4n4", "1", null, null), None)).Error);
        Assert.Equal("signup.registration.invalid", (await world.Correct.HandleAsync(new CorrectSignupCommand(ana.Id, "Ana Lima", new string('7', 200), null, null), None)).Error.Code);
    }

    [Fact]
    public async Task A_coordinator_places_only_in_their_units_and_sectors_of_them()
    {
        var (unit, sector) = (Guid.NewGuid(), Guid.NewGuid());
        var world = new DeskWorld(CompanyReach.Coordinator([unit]));
        world.ActiveUnits.Add(unit);
        world.ActiveSectors.Add(sector);
        var ana = world.Add("Ana Lima", "100", unit);

        Assert.Equal(SignupDeskErrors.NotYourUnit, (await world.Correct.HandleAsync(new CorrectSignupCommand(ana.Id, "Ana Lima", "100", Guid.NewGuid(), null), None)).Error);
        Assert.Equal(SignupDeskErrors.SectorNotOfUnit, (await world.Correct.HandleAsync(new CorrectSignupCommand(ana.Id, "Ana Lima", "100", unit, sector), None)).Error);
        world.UnitSectors.Add((unit, sector));
        Assert.True((await world.Correct.HandleAsync(new CorrectSignupCommand(ana.Id, "Ana Lima", "100", unit, sector), None)).IsSuccess);
        Assert.Equal(sector, world.Find(ana.Id).SectorId);
    }

    [Fact]
    public async Task The_whole_company_is_told_when_a_place_is_not_of_it()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        var ana = world.Add("Ana Lima", "100");

        Assert.Equal(SignupDeskErrors.UnknownUnit, (await world.Correct.HandleAsync(new CorrectSignupCommand(ana.Id, "Ana Lima", "100", Guid.NewGuid(), null), None)).Error);
        Assert.Equal(SignupDeskErrors.UnknownSector, (await world.Correct.HandleAsync(new CorrectSignupCommand(ana.Id, "Ana Lima", "100", null, Guid.NewGuid()), None)).Error);
    }
}
