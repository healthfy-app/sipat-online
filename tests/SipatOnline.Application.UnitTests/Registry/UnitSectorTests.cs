using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Application.UnitTests.Registry;

public sealed class UnitSectorTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task A_name_the_company_has_is_that_sector_and_a_new_name_is_new()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        var unit = world.Unit("Matriz");
        var solda = world.Sector("Solda");
        var result = await world.AddSectors.HandleAsync(new AddUnitSectorsCommand(unit.Id, ["SOLDA", "Pintura", "pintura"]), None);
        Assert.True(result.IsSuccess);
        Assert.Equal(2, world.Sectors.Count);
        var pintura = world.Sectors.Values.Single(sector => sector.Name == "Pintura");
        Assert.Equal(new HashSet<(Guid, Guid)> { (unit.Id, solda.Id), (unit.Id, pintura.Id) }, world.Links);
        Assert.Equal(["identity.registry.unit_sector_added"], world.Audit.Select(record => record.Action));
    }

    [Fact]
    public async Task A_sector_put_away_is_only_the_administrators_to_bring_back()
    {
        var unit = Guid.NewGuid();
        var coordinator = new RegistryWorld(CompanyReach.Coordinator([unit]));
        coordinator.Units[unit] = new RegistryEntry(unit, "Matriz", "MATRIZ", true);
        coordinator.Sector("Solda", active: false);
        var refused = await coordinator.AddSectors.HandleAsync(new AddUnitSectorsCommand(unit, ["Solda"]), None);
        Assert.Equal(("registry.sector.inactive", "O setor Solda está desativado na empresa. Peça ao administrador para reativar."), (refused.Error.Code, refused.Error.Message));
        Assert.Empty(coordinator.Links);

        var admin = new RegistryWorld(CompanyReach.Administrator);
        var matriz = admin.Unit("Matriz");
        var solda = admin.Sector("Solda", active: false);
        var brought = await admin.AddSectors.HandleAsync(new AddUnitSectorsCommand(matriz.Id, ["Solda"]), None);
        Assert.True(brought.IsSuccess);
        Assert.True(admin.Sectors[solda.Id].IsActive);
    }

    [Fact]
    public async Task Another_unit_is_as_if_it_did_not_exist()
    {
        var mine = Guid.NewGuid();
        var world = new RegistryWorld(CompanyReach.Coordinator([mine]));
        var other = world.Unit("Filial");
        var result = await world.AddSectors.HandleAsync(new AddUnitSectorsCommand(other.Id, ["Solda"]), None);
        Assert.Equal("registry.not_found", result.Error.Code);
    }

    [Fact]
    public async Task A_sector_with_people_of_the_unit_stays()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        var unit = world.Unit("Matriz");
        var sector = world.Sector("Solda");
        world.Links.Add((unit.Id, sector.Id));
        world.PeopleIn[(unit.Id, sector.Id)] = 2;
        var result = await world.RemoveSector.HandleAsync(new RemoveUnitSectorCommand(unit.Id, sector.Id), None);
        Assert.Equal(("registry.unit_sector.in_use", "2 pessoas desta unidade estão neste setor. Mude o setor delas antes."), (result.Error.Code, result.Error.Message));
        Assert.Contains((unit.Id, sector.Id), world.Links);
    }

    [Fact]
    public async Task A_sector_with_nobody_leaves_the_unit_only()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        var unit = world.Unit("Matriz");
        var sector = world.Sector("Solda");
        world.Links.Add((unit.Id, sector.Id));
        var result = await world.RemoveSector.HandleAsync(new RemoveUnitSectorCommand(unit.Id, sector.Id), None);
        Assert.True(result.IsSuccess);
        Assert.Empty(world.Links);
        Assert.True(world.Sectors.ContainsKey(sector.Id));
    }

    [Fact]
    public async Task A_sector_the_unit_does_not_have_is_not_found()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        var unit = world.Unit("Matriz");
        var result = await world.RemoveSector.HandleAsync(new RemoveUnitSectorCommand(unit.Id, Guid.NewGuid()), None);
        Assert.Equal("registry.not_found", result.Error.Code);
    }
}
