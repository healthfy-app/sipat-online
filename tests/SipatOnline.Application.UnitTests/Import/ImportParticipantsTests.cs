using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Identity.Application.Participants;
using static SipatOnline.Application.UnitTests.Import.ImportWorld;

namespace SipatOnline.Application.UnitTests.Import;

/// <summary>Who may import, what a sheet must be, and in which order the save writes, keeps and follows the people.</summary>
public sealed class ImportParticipantsTests
{
    private const string Password = "Senha123";

    [Fact]
    public async Task A_collaborator_may_not_import()
    {
        var world = new ImportWorld(CompanyReach.Collaborator);

        var result = await world.SaveAsync(Row(2, "Ana Souza", password: Password));

        Assert.Equal("identity.forbidden", result.Error.Code);
        Assert.Equal(ErrorKind.Forbidden, result.Error.Kind);
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task Outside_a_company_there_is_nothing_to_import_into()
    {
        var world = new ImportWorld(CompanyReach.Operation, inACompany: false);

        var result = await world.SaveAsync(Row(2, "Ana Souza", password: Password));

        Assert.Equal("tenant.context.required", result.Error.Code);
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task A_sheet_over_2000_lines_is_refused_before_anything_is_read()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        var rows = Enumerable.Range(2, ImportParticipants.MaximumRows + 1).Select(row => Row(row, $"Pessoa {row}", password: Password)).ToArray();

        var result = await world.SaveAsync(rows);

        Assert.Equal("import.too_many_rows", result.Error.Code);
        Assert.Equal("A carga aceita no máximo 2000 linhas.", result.Error.Message);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task A_sheet_of_2000_lines_is_read()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        var rows = Enumerable.Range(2, ImportParticipants.MaximumRows).Select(row => Row(row, $"Pessoa {row}", password: Password)).ToArray();

        var result = await world.PreviewAsync(rows);

        Assert.Equal(2000, result.Value.Created);
    }

    [Fact]
    public async Task A_default_unit_the_company_no_longer_uses_is_refused()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        var closed = world.AddUnit("Fábrica Velha", active: false);

        var result = await world.Import.HandleAsync(
            new ImportParticipantsCommand(false, [Row(2, "Ana Souza", password: Password)], DefaultUnitId: closed), CancellationToken.None);

        Assert.Equal("import.unit.invalid", result.Error.Code);
        Assert.Equal("A unidade não está na lista da empresa.", result.Error.Message);
        Assert.Equal(["unit-listed"], world.Steps);
    }

    [Fact]
    public async Task A_coordinator_sends_people_only_to_their_own_units()
    {
        var mine = Guid.NewGuid();
        var world = new ImportWorld(CompanyReach.Coordinator([mine]));
        var other = world.AddUnit("Obra Sul");

        var result = await world.Import.HandleAsync(
            new ImportParticipantsCommand(false, [Row(2, "Ana Souza", password: Password)], DefaultUnitId: other), CancellationToken.None);

        Assert.Equal("import.unit.invalid", result.Error.Code);
        Assert.Equal("Escolha uma das suas unidades.", result.Error.Message);
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task Whoever_comes_without_a_unit_goes_to_the_only_unit_of_their_coordinator()
    {
        var world = Coordinating(out var unit);

        var result = await world.SaveAsync(Row(2, "Ana Souza", password: Password));

        Assert.True(result.IsSuccess);
        Assert.Equal(unit, Assert.Single(world.Saved!.Accounts).Person.UnitId);
        Assert.Equal("unit-listed", world.Steps[0]);
    }

    [Fact]
    public async Task The_preview_only_reads()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "bia", "Bia Souza");

        var result = await world.PreviewAsync(Row(2, "Ana Souza", password: Password), Row(3, "Beatriz Souza", login: "bia"));

        Assert.Equal((1, 1, 0), (result.Value.Created, result.Value.Updated, result.Value.Unchanged));
        Assert.Equal(["load:read"], world.Steps);
        Assert.Null(world.Saved);
        Assert.Empty(world.Audit);
    }

    [Fact]
    public async Task The_save_counts_the_places_writes_the_history_saves_follows_the_people_and_only_then_commits()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.AddUnit("Obra");
        world.Add(CompanyLevel.Collaborator, "bia", "Bia Souza");

        var result = await world.SaveAsync(Row(2, "Ana Souza", password: Password), Row(3, login: "bia", unit: "Obra"));

        Assert.True(result.IsSuccess);
        Assert.Equal(["load:save", "begin", "seats:1", "audit", "save", "link", "arrived", "sync", "commit", "dispose"], world.Steps);
    }

    [Fact]
    public async Task When_the_trainings_cannot_follow_the_sheet_is_not_committed()
    {
        var world = new ImportWorld(CompanyReach.Administrator) { SyncFails = true };
        world.AddUnit("Obra");
        world.Add(CompanyLevel.Collaborator, "bia", "Bia Souza");

        await Assert.ThrowsAsync<InvalidOperationException>(() => world.SaveAsync(Row(3, login: "bia", unit: "Obra")));

        Assert.DoesNotContain("commit", world.Steps);
        Assert.Equal("dispose", world.Steps[^1]);
    }

    [Fact]
    public async Task When_the_last_places_were_taken_meanwhile_nothing_is_written()
    {
        var world = new ImportWorld(CompanyReach.Administrator)
        {
            SeatsFull = new DomainError("tenant.people_limit.reached", "A empresa chegou ao limite.", ErrorKind.Conflict),
        };

        var result = await world.SaveAsync(Row(2, "Ana Souza", password: Password));

        Assert.Same(world.SeatsFull, result.Error);
        Assert.Equal(["load:save", "begin", "seats:1", "dispose"], world.Steps);
        Assert.Empty(world.Audit);
    }

    [Fact]
    public async Task A_save_the_database_refuses_keeps_nothing_and_says_so()
    {
        var world = new ImportWorld(CompanyReach.Administrator) { SaveFails = true };

        var result = await world.SaveAsync(Row(2, "Ana Souza", password: Password));

        Assert.Equal("import.failed", result.Error.Code);
        Assert.Equal("Não foi possível gravar a carga. Nada foi alterado; tente de novo.", result.Error.Message);
        Assert.Equal(ErrorKind.Validation, result.Error.Kind);
        Assert.Equal(["load:save", "begin", "seats:1", "audit", "save", "dispose"], world.Steps);
    }

    [Fact]
    public async Task Without_the_participant_role_nobody_new_is_saved()
    {
        var world = new ImportWorld(CompanyReach.Administrator) { ParticipantRole = null };

        var result = await world.SaveAsync(Row(2, "Ana Souza", password: Password));

        Assert.Equal("import.failed", result.Error.Code);
        Assert.Equal(["load:save"], world.Steps);
    }

    [Fact]
    public async Task Without_the_participant_role_a_sheet_that_only_updates_is_saved()
    {
        var world = new ImportWorld(CompanyReach.Administrator) { ParticipantRole = null };
        world.Add(CompanyLevel.Collaborator, "bia", "Bia Souza");

        var result = await world.SaveAsync(Row(2, "Beatriz Souza", login: "bia"));

        Assert.True(result.IsSuccess);
        Assert.Equal("Beatriz Souza", Assert.Single(world.Saved!.Changed).DisplayName);
    }

    [Fact]
    public async Task New_people_get_the_participant_role()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        await world.SaveAsync(Row(2, "Ana Souza", password: Password));

        Assert.Equal(world.ParticipantRole, Assert.Single(world.Saved!.Accounts).RoleId);
    }

    [Fact]
    public async Task The_history_says_how_many_were_created_and_updated_and_whose_passwords_changed()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "bia", "Bia Souza", password: "Antiga123");

        await world.SaveAsync(Row(2, "Ana Souza", password: Password), Row(3, login: "bia", password: "Nova12345"));

        var record = Assert.Single(world.Audit);
        Assert.Equal(("identity.users.imported", "user", "created=1;updated=1;passwords=1"), (record.Action, record.SubjectType, record.SubjectId));
        Assert.Equal((world.UserId, world.CurrentTenantId, Now), (record.ActorId, record.TenantId, record.OccurredAt));
    }

    [Fact]
    public async Task Without_a_password_changed_the_history_does_not_mention_passwords()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        await world.SaveAsync(Row(2, "Ana Souza", password: Password));

        Assert.Equal("created=1;updated=0", Assert.Single(world.Audit).SubjectId);
    }

    [Fact]
    public async Task Whoever_arrives_and_whoever_moves_get_their_trainings()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        var north = world.AddUnit("Norte");
        world.AddUnit("Sul");
        var bia = world.Add(CompanyLevel.Collaborator, "bia", unit: north);

        await world.SaveAsync(Row(2, "Ana Souza", password: Password), Row(3, login: "bia", unit: "Sul"));

        Assert.Equal(Assert.Single(world.Saved!.Accounts).Person.Account.Id, Assert.Single(world.Arrived));
        Assert.Equal(new PlacementMove(bia, north, null), Assert.Single(world.Synced));
    }

    [Fact]
    public async Task A_sheet_that_adds_and_moves_nobody_asks_nothing_of_the_trainings()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "bia", "Bia Souza");

        await world.SaveAsync(Row(2, "Beatriz Souza", login: "bia"));

        Assert.Equal(["load:save", "begin", "seats:0", "audit", "save", "link", "commit", "dispose"], world.Steps);
    }

    [Fact]
    public async Task The_credentials_follow_the_order_of_the_sheet()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "bia", "Bia Souza", password: "Antiga123");

        var result = await world.PreviewAsync(Row(2, login: "bia", password: "Nova12345"), Row(3, "Ana Souza", password: Password));

        Assert.Equal([new ImportCredential(2, "Bia Souza", "bia"), new ImportCredential(3, "Ana Souza", "ana.souza")], result.Value.Credentials);
    }
}
