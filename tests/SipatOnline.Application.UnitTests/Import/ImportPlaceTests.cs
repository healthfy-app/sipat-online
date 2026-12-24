using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Identity.Domain.Import;
using static SipatOnline.Application.UnitTests.Import.ImportWorld;

namespace SipatOnline.Application.UnitTests.Import;

/// <summary>Where a line puts someone: the units and sectors the sheet names, adds or brings back, and who is left without a unit.</summary>
public sealed class ImportPlaceTests
{
    private const string Password = "Senha123";

    [Fact]
    public async Task A_unit_the_company_lacks_joins_its_list_with_the_sheet()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.SaveAsync(Row(2, "Ana Souza", unit: "  Obra   Norte ", password: Password));

        var added = Assert.Single(world.Saved!.Units);
        Assert.Equal(("Obra Norte", false), (added.Name, added.Reactivate));
        Assert.Equal(added.Id, Assert.Single(world.Saved.Accounts).Person.UnitId);
        Assert.Equal(["Obra Norte"], result.Value.NewUnits!);
    }

    [Fact]
    public async Task A_unit_the_company_stopped_using_comes_back()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        var closed = world.AddUnit("Obra Norte", active: false);

        await world.SaveAsync(Row(2, "Ana Souza", unit: "OBRA NORTE", password: Password));

        Assert.Equal(new CatalogAddition(closed, "OBRA NORTE", Reactivate: true), Assert.Single(world.Saved!.Units));
    }

    [Fact]
    public async Task A_unit_in_use_is_found_by_its_name_however_it_is_written()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        var unit = world.AddUnit("Obra Norte");

        await world.SaveAsync(Row(2, "Ana Souza", unit: "obra norte", password: Password));

        Assert.Empty(world.Saved!.Units);
        Assert.Equal(unit, Assert.Single(world.Saved.Accounts).Person.UnitId);
    }

    [Fact]
    public async Task A_sector_the_company_lacks_joins_its_list_with_the_sheet()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.SaveAsync(Row(2, "Ana Souza", sector: "Elétrica", password: Password));

        Assert.Equal(Assert.Single(world.Saved!.Sectors).Id, Assert.Single(world.Saved.Accounts).Person.SectorId);
        Assert.Equal(["Elétrica"], result.Value.NewSectors!);
    }

    [Fact]
    public async Task A_coordinator_sheet_makes_no_unit()
    {
        var world = Coordinating(out _);

        var result = await world.PreviewAsync(Row(2, "Ana Souza", unit: "Obra Nova", password: Password));

        Assert.Equal("A unidade não é uma das suas.", Assert.Single(result.Value.Rejected).Message);
        Assert.Empty(result.Value.NewUnits!);
    }

    [Fact]
    public async Task To_a_coordinator_a_unit_of_someone_else_is_not_theirs()
    {
        var world = Coordinating(out _);
        world.AddUnit("Obra Sul");

        var result = await world.PreviewAsync(Row(2, "Ana Souza", unit: "Obra Sul", password: Password));

        Assert.Equal("A unidade não é uma das suas.", Assert.Single(result.Value.Rejected).Message);
    }

    [Fact]
    public async Task A_unit_name_over_100_characters_is_refused()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Ana Souza", unit: new string('U', 101), password: Password));

        Assert.Equal("O nome da unidade pode ter até 100 caracteres.", Assert.Single(result.Value.Rejected).Message);
    }

    [Fact]
    public async Task A_sector_name_over_100_characters_is_refused()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Ana Souza", sector: new string('S', 101), password: Password));

        Assert.Equal("O nome do setor pode ter até 100 caracteres.", Assert.Single(result.Value.Rejected).Message);
    }

    [Fact]
    public async Task A_unit_only_a_refused_line_names_is_not_added()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Ana Souza", unit: "Obra Nova", password: "123"));

        Assert.Single(result.Value.Rejected);
        Assert.Empty(result.Value.NewUnits!);
    }

    [Fact]
    public async Task A_coordinator_of_many_units_must_say_where_someone_new_goes()
    {
        var world = new ImportWorld(CompanyReach.Coordinator([Guid.NewGuid(), Guid.NewGuid()]));

        var result = await world.PreviewAsync(Row(2, "Ana Souza", password: Password));

        Assert.Equal("Falta a unidade.", Assert.Single(result.Value.Rejected).Message);
    }

    [Fact]
    public async Task Someone_who_has_a_unit_stays_in_it_when_the_line_names_none()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        var unit = world.AddUnit("Obra Norte");
        var other = world.AddUnit("Obra Sul");
        world.Add(CompanyLevel.Collaborator, "bia", unit: unit);

        await world.Import.HandleAsync(new ImportParticipantsCommand(false, [Row(2, "Beatriz Souza", login: "bia")], DefaultUnitId: other), CancellationToken.None);

        Assert.Equal(unit, Assert.Single(world.Saved!.Changed).UnitId);
    }

    [Fact]
    public async Task Who_is_left_without_a_unit_is_counted_in_a_company_with_units()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.AddUnit("Obra");
        world.Add(CompanyLevel.Collaborator, "bia");

        var result = await world.PreviewAsync(Row(2, "Ana Souza", password: Password), Row(3, "Carla Souza", unit: "Obra", password: Password),
            Row(4, login: "bia"));

        Assert.Equal(2, result.Value.Unplaced);
    }

    [Fact]
    public async Task Nobody_is_counted_without_a_unit_in_a_company_without_units()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Ana Souza", password: Password));

        Assert.Equal(0, result.Value.Unplaced);
    }
}
