using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Identity.Endpoints.Import;
using SipatOnline.Identity.Endpoints.UserManagement;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// A sheet over people who already exist: what it changes, what it keeps and what a second import or a create-only one
/// does.
/// </summary>
public sealed class ParticipantImportUpdateTests : ParticipantImportScene
{
    [DockerFact]
    public async Task Import_EmptyCellKeepsExistingData()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        var sector = (await AddSectorsAsync(admin, token, "Produção")).Single();
        await ProvisionAsync(admin, token, "Joao-Existente", "Joao Existente");
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var account = await db.Users.SingleAsync(item => item.EmployeeIdentifier == "Joao-Existente");
            account.Phone = "11987654321";
            await db.SaveChangesAsync();
        }

        var result = await ImportOkAsync(admin, token, false,
            new ImportRow(2, null, "Joao-Existente", null, null, "", null, "Produção", null));

        Assert.Equal(1, result.Updated);
        var user = await FindUserAsync(factory, "Joao-Existente");
        Assert.Equal("11987654321", user.Phone);
        Assert.Equal(sector.Id, user.SectorId);
    }

    [DockerFact]
    public async Task Import_PartialSheetUpdatesSectorOnly()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        var sector = (await AddSectorsAsync(admin, token, "Produção")).Single();
        await ProvisionAsync(admin, token, "Joao-Existente", "Joao Existente");
        var row = new ImportRow(2, null, "joao-existente", null, null, null, null, "Produção", null);

        var result = await ImportOkAsync(admin, token, false, row);

        Assert.Equal((0, 1, 0), (result.Created, result.Updated, result.Unchanged));
        Assert.Empty(result.Rejected);
        Assert.Empty(result.Credentials);
        var user = await FindUserAsync(factory, "Joao-Existente");
        Assert.Equal("Joao Existente", user.DisplayName);
        Assert.Equal(sector.Id, user.SectorId);
        Assert.True(user.IsActive);

        var again = await ImportOkAsync(admin, token, false, row);
        Assert.Equal(0, again.Updated);
        Assert.Equal(1, again.Unchanged);
        using var participant = CreateClient(factory);
        await SignInAsync(participant, "Joao-Existente", "ParticipantPass123");
    }

    [DockerFact]
    public async Task Import_SameSheetTwice_NoDuplicates()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        ImportRow[] sheet = [Row(2, "Carlos Pereira"), Row(3, "beatriz  lima")];

        var first = await ImportOkAsync(admin, token, false, sheet);
        Assert.Equal(2, first.Created);
        var before = await CountUsersAsync(factory);

        var second = await ImportOkAsync(admin, token, false, sheet);

        Assert.Equal(0, second.Created);
        Assert.Equal(2, second.Rejected.Count);
        Assert.All(second.Rejected, rejection =>
            Assert.Equal("Já existe um colaborador com esse nome. Informe o login para atualizar.", rejection.Message));
        Assert.Equal(before, await CountUsersAsync(factory));
    }

    [DockerFact]
    public async Task Import_AnAdministratorIsAPersonOfTheCompanyToo()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);

        var result = await ImportOkAsync(admin, token, false,
            new ImportRow(2, "Nome Trocado", "admin-root", null, "outro@empresa.com", null, null, null, Password));

        // the sheet corrects the record of whoever administers, and nothing of the account
        Assert.Equal(1, result.Updated);
        Assert.Empty(result.Rejected);
        var user = await FindUserAsync(factory, "admin-root");
        Assert.Equal("Nome Trocado", user.DisplayName);
        Assert.Equal("outro@empresa.com", user.Email);
        using var again = (await SignInAdminAsync(factory)).Client;
    }

    [DockerFact]
    public async Task Import_UpdatesUnlockedNameButKeepsLockedName()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        await ProvisionAsync(admin, token, "livre", "Nome Antigo");
        await ProvisionAsync(admin, token, "travado", "Outro Antigo");
        var locked = await FindUserAsync(factory, "travado");
        using (var rename = await SendJsonAsync(admin, HttpMethod.Put, $"/api/admin/users/{locked.Id:D}/display-name", new ChangeDisplayNameRequest("Corrigido À Mão"), token))
            Assert.Equal(HttpStatusCode.OK, rename.StatusCode);

        var result = await ImportOkAsync(admin, token, false,
            new ImportRow(2, "NOVO NOME DA SILVA", "livre", null, null, null, null, null, null),
            new ImportRow(3, "NOME NOVO TRAVADO", "travado", null, null, null, null, null, null));

        Assert.Equal(1, result.Updated);
        Assert.Equal(1, result.Unchanged);
        Assert.Equal("Novo Nome da Silva", (await FindUserAsync(factory, "livre")).DisplayName);
        Assert.Equal("Corrigido À Mão", (await FindUserAsync(factory, "travado")).DisplayName);
    }

    [DockerFact]
    public async Task DryRun_UpdateChangesNothing()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        await AddSectorsAsync(admin, token, "Produção");
        await ProvisionAsync(admin, token, "joao", "Joao Existente");
        var before = await FindUserAsync(factory, "joao");

        var result = await ImportOkAsync(admin, token, true,
            new ImportRow(2, "JOAO NOVO", "joao", "77", "j@x.com", "11987654321", null, "Produção", null));

        Assert.Equal(1, result.Updated);
        var after = await FindUserAsync(factory, "joao");
        Assert.Equal(before.DisplayName, after.DisplayName);
        Assert.Null(after.RegistrationNumber);
        Assert.Null(after.Email);
        Assert.Null(after.Phone);
        Assert.Null(after.SectorId);
        Assert.Equal(before.ConcurrencyStamp, after.ConcurrencyStamp);
    }

    [DockerFact]
    public async Task Import_CreateOnly_RefusesSomeoneWhoExists()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        await ProvisionAsync(admin, token, "joao", "Joao Existente");
        await ProvisionAsync(admin, token, "pedro", "Pedro Existente");
        await SetRegistrationAsync(factory, "pedro", "55");
        var before = await CountUsersAsync(factory);
        const string message = "Já existe um colaborador com esse login ou matrícula.";

        var byLogin = await ImportOkAsync(admin, token, new ImportRequest(false,
            [new ImportRow(1, "Outro Nome", "joao", null, "outro@empresa.com", null, null, null, Password)], CreateOnly: true));
        var byRegistration = await ImportOkAsync(admin, token, new ImportRequest(false,
            [new ImportRow(1, "Mais Outro", null, "5.5", "mais@empresa.com", null, null, null, Password)], CreateOnly: true));
        var someoneNew = await ImportOkAsync(admin, token, new ImportRequest(false, [Row(1, "Gente Nova")], CreateOnly: true));

        Assert.Equal(new ImportRejection(1, "joao", message), Assert.Single(byLogin.Rejected));
        Assert.Equal(message, Assert.Single(byRegistration.Rejected).Message);
        Assert.Equal((0, 0, 0), (byLogin.Created + byRegistration.Created, byLogin.Updated + byRegistration.Updated, byLogin.Unchanged + byRegistration.Unchanged));
        Assert.Equal("gente.nova", Assert.Single(someoneNew.Credentials).Login);
        Assert.Equal(before + 1, await CountUsersAsync(factory));
        var joao = await FindUserAsync(factory, "joao");
        Assert.Equal("Joao Existente", joao.DisplayName);
        Assert.Null(joao.Email);
        Assert.Null((await FindUserAsync(factory, "pedro")).Email);
    }
}
