using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Participants;

namespace SipatOnline.Application.UnitTests.Participants;

/// <summary>Many people put in a unit or a sector at once, or taken out of it.</summary>
public sealed class PlacementUseCaseTests
{
    private static readonly Guid UnitA = Guid.NewGuid();
    private static readonly Guid UnitB = Guid.NewGuid();
    private static readonly Guid Sector = Guid.NewGuid();

    [Fact]
    public async Task More_people_than_the_limit_are_refused()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        var ids = Enumerable.Range(0, ChangeParticipantsPlacement.MaximumPeople + 1).Select(_ => Guid.NewGuid()).ToArray();

        var result = await world.Place.HandleAsync(new ChangeParticipantsPlacementCommand(ids, "unit", null), CancellationToken.None);

        Assert.Equal(("placement.too_many", "Escolha no máximo 2000 pessoas por vez."), (result.Error.Code, result.Error.Message));
    }

    [Fact]
    public async Task The_same_person_sent_many_times_counts_once()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator, unit: UnitA);
        var ids = Enumerable.Repeat(person, ChangeParticipantsPlacement.MaximumPeople + 1).ToArray();

        var result = await world.Place.HandleAsync(new ChangeParticipantsPlacementCommand(ids, "unit", null), CancellationToken.None);

        Assert.Equal(1, result.Value.Changed);
        Assert.Equal([person], Assert.Single(world.Records.Placed).People);
    }

    [Theory]
    [InlineData("Unit")]
    [InlineData("setor")]
    [InlineData(null)]
    public async Task The_field_is_unit_or_sector_written_as_it_is(string? field)
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);

        var result = await world.Place.HandleAsync(new ChangeParticipantsPlacementCommand([Guid.NewGuid()], field, null), CancellationToken.None);

        Assert.Equal(("placement.field.invalid", "Escolha unidade ou setor."), (result.Error.Code, result.Error.Message));
    }

    [Fact]
    public async Task A_coordinator_puts_people_only_in_their_own_units()
    {
        var world = new ParticipantWorld(CompanyReach.Coordinator([UnitA]));
        world.Places.Units.Add(UnitB);
        var person = world.Add(CompanyLevel.Collaborator, unit: UnitA);

        var result = await world.Place.HandleAsync(new ChangeParticipantsPlacementCommand([person], "unit", UnitB), CancellationToken.None);

        Assert.Equal(("profile.unit.not_yours", "Escolha uma das suas unidades."), (result.Error.Code, result.Error.Message));
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task A_coordinator_does_not_leave_people_without_a_unit()
    {
        var world = new ParticipantWorld(CompanyReach.Coordinator([UnitA]));
        var person = world.Add(CompanyLevel.Collaborator, unit: UnitA);

        var result = await world.Place.HandleAsync(new ChangeParticipantsPlacementCommand([person], "unit", null), CancellationToken.None);

        Assert.Equal("Escolha uma das suas unidades.", result.Error.Message);
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task A_unit_that_is_not_listed_is_refused()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator);

        var result = await world.Place.HandleAsync(new ChangeParticipantsPlacementCommand([person], "unit", UnitA), CancellationToken.None);

        Assert.Equal(("profile.unit.invalid", "A unidade não está na lista da empresa."), (result.Error.Code, result.Error.Message));
    }

    [Fact]
    public async Task A_coordinator_gives_only_the_sectors_of_their_units()
    {
        var world = new ParticipantWorld(CompanyReach.Coordinator([UnitA]));
        world.Places.Sectors.Add(Sector);
        world.Places.SectorsOfUnits.Add((UnitB, Sector));
        var person = world.Add(CompanyLevel.Collaborator, unit: UnitA);

        var result = await world.Place.HandleAsync(new ChangeParticipantsPlacementCommand([person], "sector", Sector), CancellationToken.None);

        Assert.Equal(("profile.sector.invalid", "O setor não está na lista da empresa."), (result.Error.Code, result.Error.Message));
        Assert.Equal([UnitA], Assert.Single(world.Places.SectorAsks));
    }

    [Fact]
    public async Task Who_is_not_theirs_to_change_or_is_already_there_stays()
    {
        var world = new ParticipantWorld(CompanyReach.Coordinator([UnitA, UnitB]));
        world.Places.Units.UnionWith([UnitA, UnitB]);
        var moves = world.Add(CompanyLevel.Collaborator, unit: UnitA, sector: Sector);
        var there = world.Add(CompanyLevel.Collaborator, unit: UnitB);
        var coordinator = world.Add(CompanyLevel.Coordinator, unit: UnitA);
        world.Add(CompanyLevel.Coordinator, unit: UnitA, id: world.Me);
        var outside = world.Add(CompanyLevel.Collaborator, unit: Guid.NewGuid());

        var result = await world.Place.HandleAsync(
            new ChangeParticipantsPlacementCommand([moves, there, coordinator, world.Me, outside], "unit", UnitB),
            CancellationToken.None);

        Assert.Equal((1, 1, 1), (result.Value.Changed, result.Value.Added, result.Value.Removed));
        Assert.Equal(["NR-35"], result.Value.ReceivedTrainings);
        var placed = Assert.Single(world.Records.Placed);
        Assert.Equal([moves], placed.People);
        Assert.Equal(PlacementField.Unit, placed.Field);
        Assert.Equal(UnitB, placed.Value);
        Assert.Equal(new PlacementMove(moves, UnitA, Sector), Assert.Single(world.Synced));
        Assert.Equal([moves], Assert.Single(world.CoordinationAsked));
        var line = Assert.Single(world.Audit);
        Assert.Equal((UserAuditActions.PlacementChanged, "unit:1"), (line.Action, line.SubjectId));
        Assert.Equal(["hold", "place", "sync", "audit", "commit", "coordination"], world.Steps);
    }

    [Fact]
    public async Task Who_was_moved_by_somebody_else_in_the_meantime_leaves_the_place_they_are_in_now()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        world.Places.Units.UnionWith([UnitA, UnitB]);
        var elsewhere = Guid.NewGuid();
        var (moves, arrived) = (world.Add(CompanyLevel.Collaborator, unit: UnitA), world.Add(CompanyLevel.Collaborator, unit: UnitA));
        world.Records.WhileWaiting = () =>
        {
            world.People[0] = world.People[0] with { UnitId = elsewhere };
            world.People[1] = world.People[1] with { UnitId = UnitB };
        };

        var result = await world.Place.HandleAsync(new ChangeParticipantsPlacementCommand([moves, arrived], "unit", UnitB), CancellationToken.None);

        Assert.Equal(1, result.Value.Changed);
        Assert.Equal(new PlacementMove(moves, elsewhere, null), Assert.Single(world.Synced));
    }

    [Fact]
    public async Task Nobody_moving_writes_nothing()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        world.Places.Units.Add(UnitA);
        var there = world.Add(CompanyLevel.Collaborator, unit: UnitA);

        var result = await world.Place.HandleAsync(new ChangeParticipantsPlacementCommand([there], "unit", UnitA), CancellationToken.None);

        Assert.Equal((0, 0, 0), (result.Value.Changed, result.Value.Added, result.Value.Removed));
        Assert.Empty(result.Value.ReceivedTrainings);
        Assert.Null(result.Value.Coordinators);
        Assert.Equal(["hold", "commit"], world.Steps);
    }

    [Fact]
    public async Task An_administrator_moves_another_administrator_to_a_sector_without_asking_about_coordination()
    {
        var world = new ParticipantWorld(CompanyReach.Administrator);
        world.Places.Sectors.Add(Sector);
        var administrator = world.Add(CompanyLevel.Administrator, unit: UnitA);

        var result = await world.Place.HandleAsync(new ChangeParticipantsPlacementCommand([administrator], "sector", Sector), CancellationToken.None);

        Assert.Equal(1, result.Value.Changed);
        Assert.Empty(result.Value.Coordinators!);
        Assert.Null(Assert.Single(world.Places.SectorAsks));
        Assert.Equal("sector:1", Assert.Single(world.Audit).SubjectId);
        Assert.Equal(["hold", "place", "sync", "audit", "commit"], world.Steps);
    }
}
