using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Identity.Endpoints.Import;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// The lines and sheets the import refuses: repeated, too long, unreadable or in scientific notation.
/// </summary>
public sealed class ParticipantImportRefusalTests : ParticipantImportScene
{
    [DockerFact]
    public async Task Import_RepeatedLineInSameSheet_RejectsSecond()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);

        var result = await ImportOkAsync(admin, token, false,
            Row(2, "Ana Xavier") with { Login = "ana.x" },
            Row(3, "Ana Xavier") with { Login = "ANA.X" },
            Row(4, "Pedro Alves"),
            Row(5, "PEDRO ALVES"),
            Row(6, "Maria Lima") with { Login = "maria.lima" },
            Row(7, "Maria Lima Duarte") with { RegistrationNumber = "77" },
            Row(8, "Outra Pessoa") with { RegistrationNumber = "7.7" });

        Assert.Equal(4, result.Created);
        Assert.Equal(
            [
                new ImportRejection(3, "ANA.X", "Login repetido: a linha 2 já usa esse login."),
                new ImportRejection(5, null, "Nome repetido: a linha 4 já tem esse nome. Informe o login para diferenciar."),
                new ImportRejection(8, "77", "Matrícula repetida: a linha 7 já tem essa matrícula.")
            ],
            result.Rejected.ToArray());
        Assert.Equal(["ana.x", "pedro.alves", "maria.lima", "77"], result.Credentials.Select(item => item.Login).ToArray());
    }

    [DockerFact]
    public async Task Import_MoreThan2000Rows_IsRefused()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        var rows = Enumerable.Range(2, 2001).Select(index => Row(index, $"Pessoa {index}")).ToArray();

        using var response = await SendJsonAsync(admin, HttpMethod.Post, "/api/admin/users/import", new ImportRequest(true, rows), token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("import.too_many_rows", await response.Content.ReadAsStringAsync());
    }

    [DockerFact]
    public async Task Import_UnreadableCharacters_RejectsTheLine()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        await AddSectorsAsync(admin, token, "Produção");
        const char Unreadable = (char)0xFFFD;
        const string message = "A linha tem caracteres ilegíveis. Salve a planilha como .xlsx ou CSV UTF-8 e envie de novo.";

        var result = await ImportOkAsync(admin, token, false,
            Row(2, $"Jo{Unreadable}o Silva"),
            Row(3, "Ana Boa") with { Sector = $"Produ{Unreadable}{Unreadable}o" },
            Row(4, "Carla Reis") with { Sector = "Produção" });

        Assert.Equal(1, result.Created);
        Assert.Equal([new ImportRejection(2, null, message), new ImportRejection(3, null, message)], result.Rejected.ToArray());
        Assert.Equal("carla.reis", Assert.Single(result.Credentials).Login);
    }

    [DockerFact]
    public async Task Import_ScientificNotation_RejectsTheLine()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        const string message = "A matrícula veio em notação científica (ex.: 1,23E+10). No Excel, formate a coluna como Texto e exporte de novo.";

        var result = await ImportOkAsync(admin, token, false,
            Row(2, "Ana Lima") with { RegistrationNumber = "1,23E+10" },
            Row(3, "Bia Lima") with { Login = "4.5E+11" },
            Row(4, "Cris Lima") with { RegistrationNumber = "12345678901" });

        Assert.Equal(1, result.Created);
        Assert.Equal([new ImportRejection(2, null, message), new ImportRejection(3, "4.5E+11", message)], result.Rejected.ToArray());
    }
}
