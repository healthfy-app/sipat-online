using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Identity.Domain.Import;
using static SipatOnline.Application.UnitTests.Import.ImportWorld;

namespace SipatOnline.Application.UnitTests.Import;

/// <summary>What a line does to someone who exists: only what it informs, and the password only of a collaborator.</summary>
public sealed class ImportUpdateTests
{
    private const string Password = "Senha123";

    [Fact]
    public async Task A_blank_cell_erases_nothing()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "bia", email: "bia@empresa.com");

        var result = await world.SaveAsync(Row(2, login: "bia"));

        Assert.Equal((0, 1), (result.Value.Updated, result.Value.Unchanged));
        Assert.Empty(world.Saved!.Changed);
    }

    [Fact]
    public async Task A_locked_name_stays()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "bia", "Bia Souza", nameLocked: true);

        var result = await world.PreviewAsync(Row(2, "Beatriz Lima", login: "bia"));

        Assert.Equal((0, 1), (result.Value.Updated, result.Value.Unchanged));
    }

    [Fact]
    public async Task What_the_line_informs_is_saved_as_it_is_kept()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        var bia = world.Add(CompanyLevel.Collaborator, "bia", "Bia Souza", registration: "100");

        await world.SaveAsync(Row(2, "BEATRIZ LIMA", login: "bia", registration: "2-00", email: " BIA@Empresa.com ", phone: "+55 (11) 98765-4321", sector: "Elétrica"));

        var changed = Assert.Single(world.Saved!.Changed);
        Assert.Equal((bia, "Beatriz Lima", "200", "bia@empresa.com", "11987654321"),
            (changed.Id, changed.DisplayName, changed.RegistrationNumber, changed.Record.Email, changed.Record.Phone));
        Assert.Equal(Assert.Single(world.Saved.Sectors).Id, changed.SectorId);
    }

    [Fact]
    public async Task The_password_of_the_sheet_becomes_a_collaborators_new_password()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        var bia = world.Add(CompanyLevel.Collaborator, "bia", "Bia Souza", password: "Antiga123");

        var result = await world.SaveAsync(Row(2, login: "bia", password: "Nova12345"));

        Assert.Equal((1, 0, 1), (result.Value.Updated, result.Value.Unchanged, result.Value.PasswordsChanged));
        Assert.Equal(new ImportCredential(2, "Bia Souza", "bia"), Assert.Single(result.Value.Credentials));
        Assert.Equal(new ImportedPassword(bia, "v:bia", "hash:Nova12345"), Assert.Single(world.Saved!.Passwords));
        Assert.Empty(world.Saved.Changed);
    }

    [Fact]
    public async Task A_new_password_on_a_line_that_also_changes_the_record_counts_the_person_once()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "bia", "Bia Souza", password: "Antiga123");

        var result = await world.PreviewAsync(Row(2, "Beatriz Lima", login: "bia", password: "Nova12345"));

        Assert.Equal((1, 0, 1), (result.Value.Updated, result.Value.Unchanged, result.Value.PasswordsChanged));
    }

    [Fact]
    public async Task A_password_already_theirs_changes_nothing()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "bia", password: "Antiga123");

        var result = await world.SaveAsync(Row(2, login: "bia", password: "Antiga123"));

        Assert.Equal((0, 1, 0), (result.Value.Updated, result.Value.Unchanged, result.Value.PasswordsChanged));
        Assert.Empty(world.Saved!.Passwords);
        Assert.Empty(result.Value.Credentials);
    }

    [Fact]
    public async Task Someone_without_a_password_gets_the_one_of_the_sheet()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "bia");

        var result = await world.PreviewAsync(Row(2, login: "bia", password: Password));

        Assert.Equal(1, result.Value.PasswordsChanged);
    }

    [Fact]
    public async Task A_password_the_platform_refuses_refuses_the_line()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "bia");

        var result = await world.PreviewAsync(Row(2, "Beatriz Lima", login: "bia", password: "123"));

        Assert.Equal(new ImportRejection(2, "bia", "A senha precisa ter de 6 a 128 caracteres."), Assert.Single(result.Value.Rejected));
    }

    [Theory]
    [InlineData("operation", CompanyLevel.Administrator)]
    [InlineData("administrator", CompanyLevel.Coordinator)]
    public async Task The_password_of_whoever_administers_is_left_to_be_changed_one_by_one(string importer, CompanyLevel level)
    {
        var world = new ImportWorld(importer == "operation" ? CompanyReach.Operation : CompanyReach.Administrator);
        world.Add(level, "chefe", "Chefe Souza", password: "Antiga123");

        var result = await world.PreviewAsync(Row(2, "Chefe Lima", login: "chefe", password: "123"));

        Assert.Equal((1, 0, 0), (result.Value.Updated, result.Value.Rejected.Count, result.Value.PasswordsChanged));
    }

    [Theory]
    [InlineData("administrator", "chefe@empresa.com")]
    [InlineData("operation", "outro@empresa.com")]
    public async Task The_email_of_an_administrator_is_only_of_who_takes_care_of_their_account(string importer, string kept)
    {
        var world = new ImportWorld(importer == "operation" ? CompanyReach.Operation : CompanyReach.Administrator);
        world.Add(CompanyLevel.Administrator, "chefe", "Chefe Souza", email: "chefe@empresa.com");

        await world.SaveAsync(Row(2, "Chefe Lima", login: "chefe", email: "outro@empresa.com"));

        var changed = Assert.Single(world.Saved!.Changed);
        Assert.Equal(("Chefe Lima", kept), (changed.DisplayName, changed.Record.Email));
    }

    [Fact]
    public async Task Ones_own_password_is_left_to_be_changed_one_by_one()
    {
        var world = new ImportWorld(CompanyReach.Operation);
        world.Add(CompanyLevel.Collaborator, "eu", password: "Antiga123", id: world.Me);

        var result = await world.PreviewAsync(Row(2, login: "eu", password: "Nova12345"));

        Assert.Equal((0, 1, 0), (result.Value.Updated, result.Value.Unchanged, result.Value.PasswordsChanged));
    }

    [Fact]
    public async Task The_registration_a_line_leaves_is_free_for_a_later_line()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "ana", registration: "100");

        var result = await world.PreviewAsync(Row(2, login: "ana", registration: "200"), Row(3, "Bia Souza", registration: "100", password: Password));

        Assert.Equal((1, 1), (result.Value.Created, result.Value.Updated));
    }

    [Fact]
    public async Task The_registration_a_line_takes_is_no_longer_free_for_a_later_line()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "ana", registration: "100");
        world.Add(CompanyLevel.Collaborator, "bia");

        var result = await world.PreviewAsync(Row(2, login: "ana", registration: "200"), Row(3, login: "bia", registration: "200"));

        Assert.Equal(new ImportRejection(3, "bia", "A matrícula pertence a outro colaborador."), Assert.Single(result.Value.Rejected));
    }
}
