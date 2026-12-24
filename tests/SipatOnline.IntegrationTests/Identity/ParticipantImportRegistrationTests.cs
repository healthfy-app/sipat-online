using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Application.Import;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// How a line of the sheet finds its person by registration or login, and what happens when the registration is of
/// someone else.
/// </summary>
public sealed class ParticipantImportRegistrationTests : ParticipantImportScene
{
    [DockerFact]
    public async Task Import_RegistrationOnly_FindsPersonWithOtherLogin()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        var sector = (await AddSectorsAsync(admin, token, "Produção")).Single();
        await ProvisionAsync(admin, token, "Joao-Existente", "Joao Existente");
        await SetRegistrationAsync(factory, "Joao-Existente", "4455");
        var before = await CountUsersAsync(factory);

        var result = await ImportOkAsync(admin, token, false,
            new ImportRow(2, null, null, "44.55", null, null, null, "Produção", null),
            new ImportRow(3, null, "joao-existente", null, null, "(11) 98765-4321", null, null, null));

        Assert.Equal((0, 1, 0), (result.Created, result.Updated, result.Unchanged));
        Assert.Equal(new ImportRejection(3, "joao-existente", "Linha repetida: essa pessoa já está na linha 2."), Assert.Single(result.Rejected));
        Assert.Equal(before, await CountUsersAsync(factory));
        var user = await FindUserAsync(factory, "Joao-Existente");
        Assert.Equal(sector.Id, user.SectorId);
        Assert.Equal("4455", user.RegistrationNumber);
    }

    [DockerFact]
    public async Task Import_RegistrationOfAnotherPerson_IsRejected()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        await ProvisionAsync(admin, token, "Joao-Existente", "Joao Existente");
        await SetRegistrationAsync(factory, "Joao-Existente", "9999");
        await ProvisionAsync(admin, token, "9999", "Pedro Login Numerico");
        var before = await CountUsersAsync(factory);
        const string message = "A matrícula pertence a outro colaborador.";

        var result = await ImportOkAsync(admin, token, false,
            new ImportRow(2, "Quem Sera", null, "9999", null, null, null, null, null),
            Row(3, "Nova Pessoa") with { Login = "nova.pessoa", RegistrationNumber = "99-99" },
            Row(4, "Outra Nova") with { Login = "outra.nova", RegistrationNumber = "123" },
            Row(5, "Mais Uma") with { Login = "mais.uma", RegistrationNumber = "1.2.3" },
            new ImportRow(6, null, "9999", "123", null, null, null, null, null));

        Assert.Equal(1, result.Created);
        Assert.Equal(0, result.Updated);
        Assert.Equal(
            [
                new ImportRejection(2, "9999", message),
                new ImportRejection(3, "nova.pessoa", message),
                new ImportRejection(5, "mais.uma", message),
                new ImportRejection(6, "9999", message)
            ],
            result.Rejected.ToArray());
        Assert.Equal(before + 1, await CountUsersAsync(factory));
        Assert.Equal("9999", (await FindUserAsync(factory, "Joao-Existente")).RegistrationNumber);
        Assert.Null((await FindUserAsync(factory, "9999")).RegistrationNumber);
    }

    [DockerFact]
    public async Task Import_UpdateRotatesStampAndFreesReplacedRegistration()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        await ProvisionAsync(admin, token, "joao", "Joao Existente");
        await SetRegistrationAsync(factory, "joao", "R0");
        var before = await FindUserAsync(factory, "joao");

        var result = await ImportOkAsync(admin, token, false,
            new ImportRow(2, null, "joao", "R1", null, null, null, null, null),
            Row(3, "Maria Nova") with { RegistrationNumber = "R0" });

        Assert.Equal((1, 1), (result.Updated, result.Created));
        Assert.Empty(result.Rejected);
        var after = await FindUserAsync(factory, "joao");
        Assert.Equal("R1", after.RegistrationNumber);
        Assert.NotEqual(before.ConcurrencyStamp, after.ConcurrencyStamp);
    }

    [DockerFact]
    public async Task Import_LegacyLoginTypedAsTheRegistration_UpdatesThatPerson()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        await ProvisionAsync(admin, token, "12.345-6", "Joao Legado");
        await ProvisionAsync(admin, token, "maria.antiga", "Maria Antiga");
        var before = await CountUsersAsync(factory);

        var result = await ImportOkAsync(admin, token, false,
            new ImportRow(2, "JOAO LEGADO", null, "12.345-6", "joao@empresa.com", null, null, null, Password),
            Row(3, "MARIA ANTIGA") with { RegistrationNumber = "999" });

        Assert.Equal((0, 1), (result.Created, result.Updated));
        Assert.Equal(new ImportRejection(3, null, "Já existe um colaborador com esse nome. Informe o login para atualizar."), Assert.Single(result.Rejected));
        Assert.Equal(before, await CountUsersAsync(factory));
        var joao = await FindUserAsync(factory, "12.345-6");
        Assert.Equal("joao@empresa.com", joao.Email);
        Assert.Equal("123456", joao.RegistrationNumber);
    }
}
