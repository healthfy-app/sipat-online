using System.Net;
using System.Net.Http.Json;
using SipatOnline.Identity.Endpoints.Platform;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.IntegrationTests.Support;
using static SipatOnline.IntegrationTests.Support.Antiforgery;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// The administrator of a company reaches neither the company directory of the operation nor its employees.
/// </summary>
public sealed class PlatformDirectoryAccessApiTests : PlatformDirectoryScene
{
    [DockerFact]
    public async Task TenantAdministrator_CannotAccessPlatformCompanyOrEmployeeDirectory()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        await InitializeDatabaseAsync(factory);
        using var client = CreateClient(factory);

        var antiforgeryToken = await GetAntiforgeryTokenAsync(client, "integration-test.localhost");
        using var loginResponse = await SendJsonWithAntiforgeryAsync(
            client,
            "integration-test.localhost",
            HttpMethod.Post,
            "/api/identity/login",
            new LoginRequest("admin-root", "AdminPassword123"),
            antiforgeryToken);
        Assert.Equal(HttpStatusCode.NoContent, loginResponse.StatusCode);

        var authCookie = Assert.Single(
            loginResponse.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("__Host-SipatOnline.Auth=", StringComparison.Ordinal))
            .Split(';', 2)[0];
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "https://ops.localhost/api/platform/companies");
        request.Headers.Add("Cookie", authCookie);

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        using var directoryRequest = new HttpRequestMessage(
            HttpMethod.Get,
            "https://ops.localhost/api/platform/users");
        directoryRequest.Headers.Add("Cookie", authCookie);
        using var directoryResponse = await client.SendAsync(directoryRequest);

        Assert.Equal(HttpStatusCode.Forbidden, directoryResponse.StatusCode);

        using var employeeRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"https://ops.localhost/api/platform/companies/{Guid.NewGuid():D}/employees");
        employeeRequest.Headers.Add("Cookie", authCookie);
        using var employeeResponse = await client.SendAsync(employeeRequest);

        Assert.Equal(HttpStatusCode.Forbidden, employeeResponse.StatusCode);

        using var provisionRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "https://ops.localhost/api/platform/users")
        {
            Content = JsonContent.Create(new CreatePlatformUserRequest(
                Guid.NewGuid(),
                "forbidden-user",
                "Conta não autorizada",
                "DemoParticipantPass123",
                "Participant"))
        };
        provisionRequest.Headers.Add("Cookie", authCookie);
        using var provisionResponse = await client.SendAsync(provisionRequest);

        Assert.Equal(HttpStatusCode.Forbidden, provisionResponse.StatusCode);
    }
}
