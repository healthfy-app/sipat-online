using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Api.Middleware;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.IntegrationTests.Tenancy.Companies;

/// <summary>
/// The API with its hosts of the operation and of companies, and the sign-in and requests that the access tests share.
/// </summary>
public abstract class CompanyAccessScene
{
    protected static HttpClient Client(SipatOnlineApiFactory factory, string host) =>
        factory.CreateClient(new() { BaseAddress = new Uri($"https://{host}"), AllowAutoRedirect = false });

    protected static async Task InitializeAsync(SipatOnlineApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
    }

    protected static async Task LoginAsync(HttpClient client, string identifier, string password, bool platform = false)
    {
        using var response = await MutateAsync(client, HttpMethod.Post,
            platform ? "/api/platform/identity/login" : "/api/identity/login", new LoginRequest(identifier, password));
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var authCookie = response.Headers.GetValues("Set-Cookie").Single(value =>
            value.StartsWith("__Host-SipatOnline.Auth=", StringComparison.Ordinal)).Split(';', 2)[0];
        client.DefaultRequestHeaders.Add("Cookie", authCookie);
    }

    protected static async Task<HttpResponseMessage> MutateAsync<T>(HttpClient client, HttpMethod method, string path, T body)
    {
        var company = client.DefaultRequestHeaders.TryGetValues(PlatformCompanyContextMiddleware.HeaderName, out var values)
            ? values.Single() : null;
        client.DefaultRequestHeaders.Remove(PlatformCompanyContextMiddleware.HeaderName);
        HttpResponseMessage tokenResponse;
        try
        {
            tokenResponse = await client.GetAsync("/api/identity/antiforgery");
        }
        finally
        {
            if (company is not null) client.DefaultRequestHeaders.Add(PlatformCompanyContextMiddleware.HeaderName, company);
        }
        using var tokenResponseLifetime = tokenResponse;
        tokenResponse.EnsureSuccessStatusCode();
        var token = await tokenResponse.Content.ReadFromJsonAsync<AntiforgeryTokenResponse>();
        Assert.NotNull(token);
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token.RequestToken);
        return await client.SendAsync(request);
    }

    protected static async Task<TenantSummary> CreateCompanyAsync(HttpClient owner, string key)
    {
        using var response = await MutateAsync(owner, HttpMethod.Post, "/api/platform/companies",
            new CreateTenantRequest(key, "Context Company", "client-admin", "Company Admin", "CompanyAdminPassword123", "Diamante"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var company = await response.Content.ReadFromJsonAsync<TenantSummary>();
        Assert.NotNull(company);
        return company;
    }

    protected static async Task AssertContextStatusAsync(HttpClient client, string company, string path, HttpStatusCode status)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(PlatformCompanyContextMiddleware.HeaderName, company);
        using var response = await client.SendAsync(request);
        Assert.Equal(status, response.StatusCode);
    }
}
