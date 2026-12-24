using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Participants;

namespace SipatOnline.Application.UnitTests.Participants;

/// <summary>The record of one participant, changed by whoever takes care of it, and the list of the records.</summary>
public sealed class ParticipantProfileUseCaseTests
{
    private static readonly Guid UnitA = Guid.NewGuid();
    private static readonly Guid UnitB = Guid.NewGuid();
    private static readonly Guid Sector = Guid.NewGuid();

    [Fact]
    public async Task Without_a_company_no_record_is_read()
    {
        var world = new ParticipantWorld(CompanyReach.Operation, inACompany: false);

        var result = await world.List.HandleAsync(new ListParticipantProfilesQuery(null, null), CancellationToken.None);

        Assert.Equal("tenant.context.required", result.Error.Code);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
        Assert.Null(world.ListedScope);
    }

    [Fact]
    public async Task A_collaborator_does_not_list_the_records()
    {
        var world = new ParticipantWorld(CompanyReach.Collaborator);

        var result = await world.List.HandleAsync(new ListParticipantProfilesQuery(null, null), CancellationToken.None);

        Assert.Equal("identity.participants.forbidden", result.Error.Code);
        Assert.Equal(ErrorKind.Forbidden, result.Error.Kind);
        Assert.Null(world.ListedScope);
    }

    [Fact]
    public async Task A_coordinator_lists_only_the_people_of_their_units()
    {
        var world = new ParticipantWorld(CompanyReach.Coordinator([UnitA]));
        var mine = world.Add(CompanyLevel.Collaborator, unit: UnitA);
        world.Add(CompanyLevel.Collaborator, unit: UnitB);
        world.Add(CompanyLevel.Collaborator);

        var result = await world.List.HandleAsync(new ListParticipantProfilesQuery(null, null), CancellationToken.None);

        Assert.Equal(mine, Assert.Single(result.Value).Id);
        Assert.Equal([UnitA], world.ListedScope!.Units);
    }

    [Fact]
    public async Task An_administrator_is_told_the_registration_is_someone_else_s()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, registration: "123456");
        var person = world.Add(CompanyLevel.Collaborator);

        var result = await world.Change.HandleAsync(Form(person, registration: "123.456"), CancellationToken.None);

        Assert.Equal("profile.registration.duplicate", result.Error.Code);
        Assert.Equal(ErrorKind.Conflict, result.Error.Kind);
        Assert.Equal("A matrícula pertence a outro colaborador.", result.Error.Message);
        Assert.Equal(["lock", "hold"], world.Steps);
    }

    [Fact]
    public async Task A_coordinator_reads_only_that_the_registration_is_in_use()
    {
        var world = new ParticipantWorld(CompanyReach.Coordinator([UnitA]));
        world.Add(CompanyLevel.Collaborator, unit: UnitB, registration: "123456");
        var person = world.Add(CompanyLevel.Collaborator, unit: UnitA);

        var result = await world.Change.HandleAsync(Form(person, unit: UnitA, registration: "123456"), CancellationToken.None);

        Assert.Equal("profile.registration.duplicate", result.Error.Code);
        Assert.Equal(
            "Essa matrícula já está em uso na empresa. Peça ao administrador para trazer a pessoa para a sua unidade.",
            result.Error.Message);
    }

    [Theory]
    [InlineData(250, true)]
    [InlineData(251, false)]
    public async Task The_email_fits_the_column(int nameLength, bool kept)
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator);

        var result = await world.Change.HandleAsync(Form(person, email: new string('a', nameLength) + "@x.com"), CancellationToken.None);

        Assert.Equal(kept, result.IsSuccess);
        if (!kept) Assert.Equal(("profile.email.invalid", ErrorKind.Validation), (result.Error.Code, result.Error.Kind));
    }

    [Fact]
    public async Task A_coordinator_gives_only_their_own_units()
    {
        var world = new ParticipantWorld(CompanyReach.Coordinator([UnitA]));
        world.Places.Units.Add(UnitB);
        var person = world.Add(CompanyLevel.Collaborator, unit: UnitA);

        var result = await world.Change.HandleAsync(Form(person, unit: UnitB), CancellationToken.None);

        Assert.Equal("profile.unit.not_yours", result.Error.Code);
        Assert.Equal("Escolha uma das suas unidades.", result.Error.Message);
        Assert.Equal(["lock", "hold"], world.Steps);
    }

    [Fact]
    public async Task A_new_unit_that_is_not_listed_is_refused()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator, unit: UnitA);

        var result = await world.Change.HandleAsync(Form(person, unit: UnitB), CancellationToken.None);

        Assert.Equal("A unidade não está na lista da empresa.", result.Error.Message);
        Assert.Equal(["lock", "hold"], world.Steps);
    }

    [Fact]
    public async Task The_unit_and_sector_the_person_has_stay_even_when_put_away()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator, unit: UnitA, sector: Sector);

        var result = await world.Change.HandleAsync(Form(person, unit: UnitA, sector: Sector, phone: "(27) 99999-1234"), CancellationToken.None);

        Assert.Equal("27999991234", result.Value.Phone);
        Assert.Empty(world.Places.SectorAsks);
    }

    [Fact]
    public async Task A_coordinator_s_sector_is_one_of_the_unit_asked_for()
    {
        var world = new ParticipantWorld(CompanyReach.Coordinator([UnitA, UnitB]));
        world.Places.Units.UnionWith([UnitA, UnitB]);
        world.Places.Sectors.Add(Sector);
        world.Places.SectorsOfUnits.Add((UnitB, Sector));
        var person = world.Add(CompanyLevel.Collaborator, unit: UnitB);

        var result = await world.Change.HandleAsync(Form(person, unit: UnitA, sector: Sector), CancellationToken.None);

        Assert.Equal(("profile.sector.invalid", "O setor não está na lista da empresa."), (result.Error.Code, result.Error.Message));
        Assert.Equal([UnitA], Assert.Single(world.Places.SectorAsks));
    }

    [Fact]
    public async Task An_administrator_gives_any_sector_of_the_company()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        world.Places.Sectors.Add(Sector);
        var person = world.Add(CompanyLevel.Collaborator);

        var result = await world.Change.HandleAsync(Form(person, sector: Sector), CancellationToken.None);

        Assert.Equal(Sector, result.Value.SectorId);
        Assert.Null(Assert.Single(world.Places.SectorAsks));
    }

    [Fact]
    public async Task Changing_only_the_contact_leaves_the_trainings_alone()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator, unit: UnitA);

        var result = await world.Change.HandleAsync(Form(person, unit: UnitA, email: " Ana@X.com "), CancellationToken.None);

        Assert.Equal(new ParticipantProfile(person, null, "ana@x.com", null, UnitA, null), result.Value);
        Assert.Equal(["lock", "hold", "change", "audit", "commit"], world.Steps);
        var line = Assert.Single(world.Audit);
        Assert.Equal((UserAuditActions.ProfileChanged, "user", person.ToString("D")), (line.Action, line.SubjectType, line.SubjectId));
    }

    [Fact]
    public async Task A_new_unit_brings_its_trainings_and_tells_what_the_person_coordinates()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        world.Places.Units.Add(UnitB);
        var person = world.Add(CompanyLevel.Coordinator, unit: UnitA, sector: Sector);
        var coordinates = new MovedCoordinator(person, "Pessoa", UnitB, "Unidade B", []);
        world.Coordinators.Add(coordinates);

        var result = await world.Change.HandleAsync(Form(person, unit: UnitB), CancellationToken.None);

        Assert.Same(coordinates, result.Value.Moved);
        Assert.Equal(new PlacementMove(person, UnitA, Sector), Assert.Single(world.Synced));
        Assert.Equal(["lock", "hold", "change", "sync", "audit", "commit", "coordination"], world.Steps);
    }

    [Fact]
    public async Task A_new_sector_alone_asks_nothing_about_the_coordination()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        world.Places.Sectors.Add(Sector);
        var person = world.Add(CompanyLevel.Coordinator, unit: UnitA);

        var result = await world.Change.HandleAsync(Form(person, unit: UnitA, sector: Sector), CancellationToken.None);

        Assert.Null(result.Value.Moved);
        Assert.Equal(["lock", "hold", "change", "sync", "audit", "commit"], world.Steps);
    }

    [Fact]
    public async Task Whoever_a_sheet_moved_in_the_meantime_leaves_the_place_they_are_in_now()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        world.Places.Units.Add(UnitB);
        var elsewhere = Guid.NewGuid();
        var person = world.Add(CompanyLevel.Collaborator, unit: UnitA);
        world.Records.WhileWaiting = () => world.People[0] = world.People[0] with { UnitId = elsewhere };

        var result = await world.Change.HandleAsync(Form(person, unit: UnitB), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(new PlacementMove(person, elsewhere, null), Assert.Single(world.Synced));
    }

    [Fact]
    public async Task A_registration_somebody_else_took_in_the_meantime_is_refused()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator);
        world.Records.WhileWaiting = () => world.Add(CompanyLevel.Collaborator, registration: "123456");

        var result = await world.Change.HandleAsync(Form(person, registration: "123456"), CancellationToken.None);

        Assert.Equal("profile.registration.duplicate", result.Error.Code);
        Assert.Empty(world.Records.Changed);
    }

    [Theory]
    [InlineData("rita@empresa.com")]
    [InlineData(null)]
    public async Task An_administrator_does_not_change_the_email_of_another_one(string? theirs)
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        var other = world.Add(CompanyLevel.Administrator, email: theirs);

        var result = await world.Change.HandleAsync(Form(other, email: "eu@empresa.com"), CancellationToken.None);

        Assert.Equal(("profile.email.administrator", ErrorKind.Forbidden), (result.Error.Code, result.Error.Kind));
        Assert.Empty(world.Records.Changed);
    }

    [Fact]
    public async Task An_administrator_still_corrects_the_rest_of_the_record_of_another_one()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        var other = world.Add(CompanyLevel.Administrator, email: "Rita@Empresa.com");

        var result = await world.Change.HandleAsync(Form(other, email: "rita@empresa.com", phone: "27999991234"), CancellationToken.None);

        Assert.Equal("27999991234", result.Value.Phone);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_email_of_an_administrator_is_changed_by_the_operation_or_by_themselves(bool operation)
    {
        var world = new ParticipantWorld(operation ? CompanyReach.Operation : CompanyReach.Administrator);
        var rita = world.Add(CompanyLevel.Administrator, id: operation ? null : world.Me, email: "rita@empresa.com");

        var result = await world.Change.HandleAsync(Form(rita, email: "rita.souza@empresa.com"), CancellationToken.None);

        Assert.Equal("rita.souza@empresa.com", result.Value.Email);
    }

    private static ChangeParticipantProfileCommand Form(
        Guid person,
        Guid? unit = null,
        Guid? sector = null,
        string? registration = null,
        string? email = null,
        string? phone = null) =>
        new(person, registration, email, phone, unit, sector);
}
