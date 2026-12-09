using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Import;
using static SipatOnline.Application.UnitTests.Import.ImportWorld;

namespace SipatOnline.Application.UnitTests.Import;

/// <summary>What a line makes of someone new: what it needs, the login it gets, and how many more fit.</summary>
public sealed class ImportCreationTests
{
    private const string Password = "Senha123";

    [Fact]
    public async Task Someone_new_is_saved_with_what_the_line_brings_and_the_registration_as_the_login()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        await world.SaveAsync(Row(2, "MARIA DA SILVA", registration: "12.3", email: "Maria@Empresa.com", phone: "11 98765-4321", password: Password));

        var account = Assert.Single(world.Saved!.Accounts);
        var person = account.Person;
        Assert.Equal(("Maria da Silva", "123", "123"), (person.Name, person.Login, person.NormalizedLogin));
        Assert.Equal(("123", "maria@empresa.com", "11987654321"), (person.RegistrationNumber, person.Email, person.Phone));
        Assert.Equal((Now, "hash:" + Password), (person.CreatedAt, account.PasswordHash));
    }

    [Fact]
    public async Task Someone_new_needs_a_name()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, login: "novo", password: Password));

        Assert.Equal(new ImportRejection(2, "novo", "Informe o nome."), Assert.Single(result.Value.Rejected));
    }

    [Theory]
    [InlineData("registration", "Falta a matrícula, obrigatória nesta empresa.")]
    [InlineData("email", "Falta o e-mail, obrigatório nesta empresa.")]
    [InlineData("phone", "Falta o telefone, obrigatório nesta empresa.")]
    [InlineData("unit", "Falta a unidade, obrigatória nesta empresa.")]
    [InlineData("sector", "Falta o setor, obrigatório nesta empresa.")]
    public async Task What_the_company_requires_of_someone_new_is_asked_for(string field, string message)
    {
        var world = new ImportWorld(CompanyReach.Administrator)
        {
            Rules = new RequiredProfileFields(field == "registration", field == "email", field == "phone", field == "unit", field == "sector"),
        };

        var result = await world.PreviewAsync(Row(2, "Ana Souza", password: Password));

        Assert.Equal(message, Assert.Single(result.Value.Rejected).Message);
    }

    [Fact]
    public async Task What_the_company_requires_is_asked_for_in_order()
    {
        var world = new ImportWorld(CompanyReach.Administrator) { Rules = new RequiredProfileFields(true, true, true, true, true) };

        var result = await world.PreviewAsync(Row(2, "Ana Souza", password: Password));

        Assert.Equal("Falta a matrícula, obrigatória nesta empresa.", Assert.Single(result.Value.Rejected).Message);
    }

    [Fact]
    public async Task A_registration_someone_has_is_not_given_to_someone_new()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "ana", registration: "555");

        var result = await world.PreviewAsync(Row(2, "Bia Souza", login: "bia", registration: "555", password: Password));

        Assert.Equal(new ImportRejection(2, "bia", "A matrícula pertence a outro colaborador."), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task A_name_the_company_has_is_refused_without_a_login()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "ana.velha", "Ana Souza");

        var result = await world.PreviewAsync(Row(2, "ANA SOUZA", password: Password));

        Assert.Equal(new ImportRejection(2, null, "Já existe um colaborador com esse nome. Informe o login para atualizar."),
            Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task A_name_the_company_has_is_taken_with_a_login_of_its_own()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "ana.velha", "Ana Souza");

        var result = await world.PreviewAsync(Row(2, "Ana Souza", login: "ana.nova", password: Password));

        Assert.Equal(1, result.Value.Created);
    }

    [Fact]
    public async Task A_coordinator_is_not_told_a_name_of_another_unit()
    {
        var world = Coordinating(out _);
        world.Add(CompanyLevel.Collaborator, "ana.velha", "Ana Souza", unit: Guid.NewGuid());

        var result = await world.PreviewAsync(Row(2, "Ana Souza", password: Password));

        Assert.Equal(1, result.Value.Created);
    }

    [Fact]
    public async Task A_made_login_skips_the_logins_taken_and_the_ones_later_lines_name()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "ana.souza", "Ana Paula Souza");

        var result = await world.PreviewAsync(Row(2, "Ana Souza", password: Password), Row(3, "Ana Lima", login: "ana.souza2", password: Password));

        Assert.Equal([new ImportCredential(2, "Ana Souza", "ana.souza3"), new ImportCredential(3, "Ana Lima", "ana.souza2")], result.Value.Credentials);
    }

    [Fact]
    public async Task A_name_with_no_letters_makes_a_login_of_its_own()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "***", password: Password), Row(3, "---", password: Password));

        Assert.Equal(["participante", "participante2"], result.Value.Credentials.Select(credential => credential.Login));
    }

    [Fact]
    public async Task Someone_new_without_a_password_is_refused_with_the_login_they_would_get()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Ana Souza"));

        Assert.Equal(new ImportRejection(2, "ana.souza", "A senha não atende aos requisitos."), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task When_the_company_is_full_the_lines_that_fit_go_in()
    {
        var world = new ImportWorld(CompanyReach.Administrator) { Seats = new CompanySeats(1, "A empresa chegou ao limite.") };

        var result = await world.PreviewAsync(Row(2, "Ana Souza", password: Password), Row(3, "Bia Souza", password: Password));

        Assert.Equal(1, result.Value.Created);
        Assert.Equal(new ImportRejection(3, "bia.souza", "A empresa chegou ao limite."), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task A_line_left_out_for_room_still_holds_its_registration()
    {
        var world = new ImportWorld(CompanyReach.Administrator) { Seats = new CompanySeats(1, "A empresa chegou ao limite.") };

        var result = await world.PreviewAsync(Row(2, "Ana Souza", registration: "1", password: Password),
            Row(3, "Bia Souza", registration: "2", password: Password), Row(4, "Carla Souza", registration: "2", password: Password));

        Assert.Equal("Matrícula repetida: a linha 3 já tem essa matrícula.", result.Value.Rejected[1].Message);
    }
}
