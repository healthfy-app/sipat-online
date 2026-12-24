using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Endpoints.Registry;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// A company with its administrator signed in and the calls on the records of its people that the profile tests share.
/// </summary>
public abstract class ParticipantProfileScene
{
    protected static async Task<IReadOnlyList<RegistryItem>> AddSectorsAsync(HttpClient client, string token, params string[] names)
    {
        using var response = await SendJsonAsync(client, HttpMethod.Post, "/api/admin/registry/sectors", new AddRegistryItemsRequest(names), token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var registry = await response.Content.ReadFromJsonAsync<CompanyRegistry>();
        Assert.NotNull(registry);
        return registry.Sectors;
    }

    protected static async Task ProvisionAsync(HttpClient client, string token, string login, string name)
    {
        using var created = await SendJsonAsync(client, HttpMethod.Post, "/api/admin/users",
            new ProvisionUserRequest(login, name, "ParticipantPass123", PlatformRoles.Participant), token);
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
    }

    protected static async Task<PlatformIdentityUser> FindUserAsync(SipatOnlineApiFactory factory, string login)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        return await db.Users.AsNoTracking().SingleAsync(user => user.EmployeeIdentifier == login);
    }

    protected static async Task<SipatOnlineApiFactory> CreateFactoryAsync(TestDatabase postgres)
    {
        var factory = new SipatOnlineApiFactory(postgres.ConnectionString, false);
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
        return factory;
    }

    protected static async Task<(HttpClient Client, string Token)> SignInAdminAsync(SipatOnlineApiFactory factory)
    {
        var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://integration-test.localhost"),
            AllowAutoRedirect = false
        });
        var token = await GetAntiforgeryTokenAsync(client);
        using var response = await SendJsonAsync(client, HttpMethod.Post, "/api/identity/login", new LoginRequest("admin-root", "AdminPassword123"), token);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return (client, await GetAntiforgeryTokenAsync(client));
    }

    protected static async Task<string> GetAntiforgeryTokenAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/identity/antiforgery");
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<AntiforgeryTokenResponse>();
        Assert.NotNull(token?.RequestToken);
        return token.RequestToken;
    }

    protected static async Task<HttpResponseMessage> SendJsonAsync<TRequest>(HttpClient client, HttpMethod method, string path, TRequest body, string token)
    {
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        return await client.SendAsync(request);
    }
}
