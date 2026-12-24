using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Identity.Domain.Import;
using SipatOnline.Identity.Domain.Users;
using static SipatOnline.Application.UnitTests.Import.ImportWorld;

namespace SipatOnline.Application.UnitTests.Import;

/// <summary>How a line is read and whom it names: what is refused before anything changes, and what each refusal shows.</summary>
public sealed class ImportLineReadingTests
{
    private const string Password = "Senha123";
    private const string InUse = "Esse login já está em uso na empresa. Peça ao administrador para trazer a pessoa para a sua unidade.";

    [Fact]
    public async Task A_line_read_in_the_wrong_encoding_is_refused_with_the_login_it_brought()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Jos� Silva", login: "  jose  ", password: Password));

        Assert.Equal(new ImportRejection(2, "jose",
            "A linha tem caracteres ilegíveis. Salve a planilha como .xlsx ou CSV UTF-8 e envie de novo."), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task A_login_Excel_turned_into_scientific_notation_is_refused()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Ana Souza", login: "1,23E+10", password: Password));

        Assert.Equal(new ImportRejection(2, "1,23E+10", UserErrors.ScientificNotation), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task A_phone_without_its_area_code_is_refused()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Ana Souza", phone: "98765-4321", password: Password));

        Assert.Equal(new ImportRejection(2, null, "O telefone precisa ter DDD e 8 ou 9 dígitos."), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task An_email_over_256_characters_is_refused()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Ana Souza", email: new string('a', 245) + "@empresa.com", password: Password));

        Assert.Equal(new ImportRejection(2, null, "O e-mail informado não é válido."), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task An_email_of_256_characters_is_taken()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Ana Souza", email: new string('a', 244) + "@empresa.com", password: Password));

        Assert.Equal(1, result.Value.Created);
    }

    [Fact]
    public async Task A_name_over_150_characters_is_refused()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, new string('A', 151), password: Password));

        Assert.Equal("O nome deve ter no máximo 150 caracteres.", Assert.Single(result.Value.Rejected).Message);
    }

    [Fact]
    public async Task A_login_longer_than_the_limit_as_it_was_written_is_refused()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        // composed, it fits; as it was written, it has 130 characters
        var login = string.Concat(Enumerable.Repeat("é", 65));

        var result = await world.PreviewAsync(Row(2, "Ana Souza", login: login, password: Password));

        Assert.Equal(new ImportRejection(2, login, "O login deve ter no máximo 128 caracteres."), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task Only_the_registration_names_whoever_has_it()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "ana", registration: "123456");

        var result = await world.PreviewAsync(Row(2, "Ana Paula", registration: "12.345-6"));

        Assert.Equal((0, 1), (result.Value.Created, result.Value.Updated));
    }

    [Fact]
    public async Task A_registration_that_was_the_old_login_as_typed_still_names_the_person()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "12.345-6");

        var result = await world.PreviewAsync(Row(2, registration: "12.345-6", email: "ana@empresa.com"));

        Assert.Equal((0, 1), (result.Value.Created, result.Value.Updated));
    }

    [Fact]
    public async Task Two_new_people_with_one_registration_are_refused_from_the_second()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Ana Souza", registration: "777", password: Password),
            Row(3, "Bia Souza", registration: "777", password: Password));

        Assert.Equal(new ImportRejection(3, "777", "Matrícula repetida: a linha 2 já tem essa matrícula."), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task A_registration_two_people_already_share_belongs_to_neither()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "ana", registration: "555");
        world.Add(CompanyLevel.Collaborator, "bia", registration: "555");

        var result = await world.PreviewAsync(Row(2, "Ana Souza", registration: "555"));

        Assert.Equal(new ImportRejection(2, "555", "A matrícula pertence a outro colaborador."), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task To_an_administrator_a_registration_of_someone_else_is_said_to_be_theirs()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "ana", registration: "555");
        world.Add(CompanyLevel.Collaborator, "bia");

        var result = await world.PreviewAsync(Row(2, login: "bia", registration: "555"));

        Assert.Equal(new ImportRejection(2, "bia", "A matrícula pertence a outro colaborador."), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task To_a_coordinator_a_registration_of_someone_else_only_says_the_login_is_in_use()
    {
        var world = Coordinating(out var unit);
        world.Add(CompanyLevel.Collaborator, "ana", unit: Guid.NewGuid(), registration: "555");
        world.Add(CompanyLevel.Collaborator, "bia", unit: unit);

        var result = await world.PreviewAsync(Row(2, login: "bia", registration: "555"));

        Assert.Equal(new ImportRejection(2, "bia", InUse), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task A_coordinator_is_not_told_that_someone_of_another_unit_exists()
    {
        var world = Coordinating(out _);
        world.Add(CompanyLevel.Collaborator, "bia", unit: Guid.NewGuid());

        var result = await world.PreviewAsync(Row(2, "Bia Souza", login: "bia"));

        Assert.Equal(new ImportRejection(2, "bia", InUse), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task A_coordinator_does_not_change_another_coordinator()
    {
        var world = Coordinating(out var unit);
        world.Add(CompanyLevel.Coordinator, "carla", unit: unit);

        var result = await world.PreviewAsync(Row(2, "Carla Souza", login: "carla"));

        Assert.Equal(new ImportRejection(2, "carla", "Quem cuida do cadastro dessa pessoa é o administrador da empresa."),
            Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task The_form_of_one_person_never_overwrites_someone()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "bia");

        var result = await world.Import.HandleAsync(
            new ImportParticipantsCommand(true, [Row(2, "Bia Souza", login: "bia", password: Password)], CreateOnly: true), CancellationToken.None);

        Assert.Equal(new ImportRejection(2, "bia", "Já existe um colaborador com esse login ou matrícula."), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task The_same_person_twice_is_refused_from_the_second_line()
    {
        var world = new ImportWorld(CompanyReach.Administrator);
        world.Add(CompanyLevel.Collaborator, "bia");

        var result = await world.PreviewAsync(Row(2, login: "bia", email: "bia@empresa.com"), Row(3, login: "BIA", phone: "11987654321"));

        Assert.Equal(new ImportRejection(3, "BIA", "Linha repetida: essa pessoa já está na linha 2."), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task The_same_new_login_twice_is_refused_from_the_second_line()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Ana Souza", login: "ana.s", password: Password), Row(3, "Ana Sousa", login: "ana.s", password: Password));

        Assert.Equal(new ImportRejection(3, "ana.s", "Login repetido: a linha 2 já usa esse login."), Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task The_same_new_name_twice_without_a_login_is_refused_from_the_second_line()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Ana Souza", password: Password), Row(3, "ANA SOUZA", password: Password));

        Assert.Equal(new ImportRejection(3, null, "Nome repetido: a linha 2 já tem esse nome. Informe o login para diferenciar."),
            Assert.Single(result.Value.Rejected));
    }

    [Fact]
    public async Task A_refused_line_leaves_its_person_to_a_later_line()
    {
        var world = new ImportWorld(CompanyReach.Administrator);

        var result = await world.PreviewAsync(Row(2, "Ana Souza", login: "ana.s", password: "123"), Row(3, "Ana Souza", login: "ana.s", password: Password));

        Assert.Equal((1, 2), (result.Value.Created, Assert.Single(result.Value.Rejected).Row));
    }
}
