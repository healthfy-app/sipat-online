using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Provisioning;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

/// <summary>The last day a company is open is saved by the store and read per request, without waiting for the cache when it changes.</summary>
public sealed class CompanyAccessReaderTests
{
    [DockerFact]
    public async Task Reads_the_saved_date_and_forgets_it_when_it_changes()
    {
        var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        await using var _ = postgres;
        await using var factory = new SipatOnlineApiFactory(postgres.GetConnectionString());
        await using (var init = factory.Services.CreateAsyncScope())
            await init.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);

        using var operation = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://ops.localhost"), AllowAutoRedirect = false });
        using var login = await WriteAsync(operation, "/api/platform/identity/login", new LoginRequest("platform-operator", "PlatformPassword123"));
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        using var created = await WriteAsync(operation, "/api/platform/companies",
            new CreateTenantRequest("aurora", "Empresa Aurora", "aurora-admin", "Admin", "AdminPassword123", "Bronze"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var companyId = (await created.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetGuid();

        await using var scope = factory.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ICompanySettingsStore>();
        var reader = scope.ServiceProvider.GetRequiredService<ICompanyAccessReader>();
        var company = (await store.FindAsync(companyId, CancellationToken.None))!;

        Assert.Equal(CompanyAccess.Open, await reader.GetAsync(companyId, CancellationToken.None));

        await store.SaveAsync(company with { AccessUntil = new DateOnly(2027, 1, 15) }, CancellationToken.None);
        Assert.Equal(new DateOnly(2027, 1, 15), (await reader.GetAsync(companyId, CancellationToken.None)).Until);

        await store.SaveAsync(company with { AccessUntil = null }, CancellationToken.None);
        Assert.Equal(CompanyAccess.Open, await reader.GetAsync(companyId, CancellationToken.None));
    }

    /// <summary>A write with the antiforgery token, as the operation's pages send it.</summary>
    private static async Task<HttpResponseMessage> WriteAsync(HttpClient client, string path, object body)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        return await client.SendAsync(request);
    }
}
