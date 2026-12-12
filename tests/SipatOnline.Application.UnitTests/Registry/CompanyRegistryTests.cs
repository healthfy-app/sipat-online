using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Registry;

namespace SipatOnline.Application.UnitTests.Registry;

public sealed class CompanyRegistryTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task A_collaborator_does_not_see_the_lists()
    {
        var world = new RegistryWorld(CompanyReach.Collaborator);
        var result = await world.Get.HandleAsync(new GetCompanyRegistryQuery(), None);
        Assert.Equal("identity.forbidden", result.Error.Code);
    }

    [Fact]
    public async Task Names_are_tidied_and_one_the_company_has_is_skipped()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        world.Unit("Matriz");
        var result = await world.Add.HandleAsync(new AddRegistryItemsCommand(RegistryKind.Unit, ["  Filial   Sul ", "MATRIZ", "", "Filial Sul"]), None);
        Assert.True(result.IsSuccess);
        Assert.Equal(["Filial Sul", "Matriz"], result.Value.Units.Select(unit => unit.Name));
        Assert.Equal(["identity.registry.unit_added"], world.Audit.Select(record => record.Action));
    }

    [Fact]
    public async Task Nothing_new_saves_nothing()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        world.Sector("Solda");
        var result = await world.Add.HandleAsync(new AddRegistryItemsCommand(RegistryKind.Sector, ["solda"]), None);
        Assert.True(result.IsSuccess);
        Assert.Equal(0, world.Saves);
    }

    [Fact]
    public async Task A_name_too_long_adds_nothing()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        var result = await world.Add.HandleAsync(new AddRegistryItemsCommand(RegistryKind.Unit, ["Boa", new string('a', 101)]), None);
        Assert.Equal("registry.name.invalid", result.Error.Code);
        Assert.Empty(world.Units);
    }

    [Fact]
    public async Task A_coordinator_does_not_change_the_company_lists()
    {
        var unit = Guid.NewGuid();
        var world = new RegistryWorld(CompanyReach.Coordinator([unit]));
        var result = await world.Add.HandleAsync(new AddRegistryItemsCommand(RegistryKind.Unit, ["Nova"]), None);
        Assert.Equal(("identity.forbidden", "Só o administrador altera as listas da empresa."), (result.Error.Code, result.Error.Message));
    }

    [Fact]
    public async Task Someone_saving_the_same_name_at_once_is_a_duplicate()
    {
        var world = new RegistryWorld(CompanyReach.Administrator) { Race = true };
        var result = await world.Add.HandleAsync(new AddRegistryItemsCommand(RegistryKind.Unit, ["Matriz"]), None);
        Assert.Equal("registry.name.duplicate", result.Error.Code);
    }

    [Fact]
    public async Task Renaming_to_a_name_of_another_is_a_duplicate()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        world.Unit("Matriz");
        var other = world.Unit("Filial");
        var result = await world.Update.HandleAsync(new UpdateRegistryItemCommand(RegistryKind.Unit, other.Id, " matriz ", null), None);
        Assert.Equal("registry.name.duplicate", result.Error.Code);
    }

    [Fact]
    public async Task An_update_that_changes_nothing_writes_nothing()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        var unit = world.Unit("Matriz");
        var result = await world.Update.HandleAsync(new UpdateRegistryItemCommand(RegistryKind.Unit, unit.Id, "Matriz", true), None);
        Assert.True(result.IsSuccess);
        Assert.Equal(0, world.Saves);
        Assert.Empty(world.Audit);
    }

    [Fact]
    public async Task Putting_away_keeps_the_name_and_counts_the_people()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        var sector = world.Sector("Solda");
        world.InUse.Add(sector.Id);
        var result = await world.Update.HandleAsync(new UpdateRegistryItemCommand(RegistryKind.Sector, sector.Id, null, false), None);
        Assert.Equal(new RegistryItem(sector.Id, "Solda", false, 3), result.Value);
        Assert.False(world.Sectors[sector.Id].IsActive);
        Assert.Equal(["identity.registry.sector_updated"], world.Audit.Select(record => record.Action));
    }

    [Fact]
    public async Task An_item_in_use_is_only_put_away()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        var unit = world.Unit("Matriz");
        world.InUse.Add(unit.Id);
        var result = await world.Drop.HandleAsync(new RemoveRegistryItemCommand(RegistryKind.Unit, unit.Id), None);
        Assert.False(result.Value.Deleted);
        Assert.False(world.Units[unit.Id].IsActive);
    }

    [Fact]
    public async Task A_unit_nobody_has_is_deleted_and_its_coordinators_stop()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        var unit = world.Unit("Matriz");
        var coordinator = Guid.NewGuid();
        world.Coordinators[unit.Id] = [coordinator];
        var result = await world.Drop.HandleAsync(new RemoveRegistryItemCommand(RegistryKind.Unit, unit.Id), None);
        Assert.True(result.Value.Deleted);
        Assert.Empty(world.Units);
        Assert.Equal([("identity.coordination.removed", $"{coordinator:D}:{unit.Id:D}"), ("identity.registry.unit_removed", unit.Id.ToString("D"))],
            world.Audit.Select(record => (record.Action, record.SubjectId)));
    }

    [Fact]
    public async Task Removing_what_is_not_there_is_not_found()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        var result = await world.Drop.HandleAsync(new RemoveRegistryItemCommand(RegistryKind.Sector, Guid.NewGuid()), None);
        Assert.Equal("registry.not_found", result.Error.Code);
    }

    [Fact]
    public async Task Rules_that_did_not_change_are_not_saved()
    {
        var world = new RegistryWorld(CompanyReach.Administrator);
        var same = await world.Rules.HandleAsync(new SaveProfileRulesCommand(ProfileRules.None), None);
        var other = new ProfileRules(false, true, false, false, false);
        var changed = await world.Rules.HandleAsync(new SaveProfileRulesCommand(other), None);
        Assert.Equal((ProfileRules.None, other), (same.Value, changed.Value));
        Assert.Equal(other, world.StoredRules);
        Assert.Equal(["identity.registry.rules_changed"], world.Audit.Select(record => record.Action));
    }
}
