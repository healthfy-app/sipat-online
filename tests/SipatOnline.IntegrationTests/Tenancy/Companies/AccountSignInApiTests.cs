using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Platform;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Companies;

/// <summary>
/// The password a person may choose, and a second operator of the platform who signs in.
/// </summary>
public sealed class AccountSignInApiTests : CompanyAccessScene
{
    [DockerFact]
    public async Task Passwords_OnlyNeedSixCharacters_AndCanBeUsedToSignIn()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString, true);
        await InitializeAsync(factory);
        using var owner = Client(factory, "ops.localhost");
        await LoginAsync(owner, "platform-operator", "PlatformPassword123", true);
        var company = await CreateCompanyAsync(owner, "simple-passwords");

        // 5 caracteres: curto demais
        using (var tooShort = await MutateAsync(owner, HttpMethod.Post, "/api/platform/users",
            new CreatePlatformUserRequest(company.Id, "operador-5", "Operador Cinco", "abcde", "Participant")))
            Assert.Equal(HttpStatusCode.BadRequest, tooShort.StatusCode);

        // 6 caracteres, só minúsculas e sem número: aceita, e a pessoa consegue entrar
        using (var simple = await MutateAsync(owner, HttpMethod.Post, "/api/platform/users",
            new CreatePlatformUserRequest(company.Id, "operador-6", "Operador Seis", "abcdef", "Participant")))
            Assert.Equal(HttpStatusCode.Created, simple.StatusCode);

        // login repetido com senha fraca: o login é dito antes, para o formulário não voltar duas vezes
        using (var taken = await MutateAsync(owner, HttpMethod.Post, "/api/platform/users",
            new CreatePlatformUserRequest(company.Id, "OPERADOR-6", "Operador Seis", "abc", "Participant")))
        {
            Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
            Assert.Contains("identity.login_identifier.duplicate", await taken.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }

        using var participant = Client(factory, "simple-passwords.localhost");
        await LoginAsync(participant, "operador-6", "abcdef");
    }

    [DockerFact]
    public async Task Operator_CreatesAnotherOperator_WhoSignsInAndReachesThePlatform()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString, true);
        await InitializeAsync(factory);
        using var owner = Client(factory, "ops.localhost");
        await LoginAsync(owner, "platform-operator", "PlatformPassword123", true);
        const string path = "/api/platform/operators";
        var request = new { loginIdentifier = "second.operator", displayName = "Second Operator", initialPassword = "SecondPassword123" };

        using (var created = await MutateAsync(owner, HttpMethod.Post, path, request))
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using (var repeated = await MutateAsync(owner, HttpMethod.Post, path, request with { loginIdentifier = "SECOND.operator" }))
            Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
        using (var weak = await MutateAsync(owner, HttpMethod.Post, path, request with { loginIdentifier = "third.operator", initialPassword = "abc" }))
            Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);

        using var second = Client(factory, "ops.localhost");
        await LoginAsync(second, "second.operator", "SecondPassword123", true);
        Assert.Equal(HttpStatusCode.OK, (await second.GetAsync("/api/platform/companies")).StatusCode);
        var operators = await second.GetFromJsonAsync<JsonElement[]>(path);
        Assert.Equal(["platform-operator", "second.operator"], operators!.Select(item => item.GetProperty("loginIdentifier").GetString()!).Order());

        using var administrator = Client(factory, "integration-test.localhost");
        await LoginAsync(administrator, "admin-root", "AdminPassword123");
        // at a company's address the routes of the operation do not exist
        Assert.Equal(HttpStatusCode.NotFound, (await administrator.GetAsync(path)).StatusCode);
    }
}
