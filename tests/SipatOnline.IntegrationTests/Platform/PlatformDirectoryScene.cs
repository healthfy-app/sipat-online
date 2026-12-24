using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// The requests and the database set up that the tests of the company directory of the operation share.
/// </summary>
public abstract class PlatformDirectoryScene
{
    protected static HttpClient CreateClient(SipatOnlineApiFactory factory, string host = "integration-test.localhost") =>
        factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"https://{host}"),
            AllowAutoRedirect = false
        });

    protected static async Task InitializeDatabaseAsync(SipatOnlineApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider
            .GetRequiredService<DatabaseInitializer>()
            .InitializeAsync(CancellationToken.None);
    }

    protected static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string host)
    {
        using var response = await client.GetAsync($"https://{host}/api/identity/antiforgery");
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<AntiforgeryTokenResponse>();
        Assert.NotNull(token?.RequestToken);
        return token.RequestToken;
    }

    protected static async Task<HttpResponseMessage> SendJsonWithAntiforgeryAsync<TRequest>(
        HttpClient client,
        string host,
        HttpMethod method,
        string path,
        TRequest requestBody,
        string token)
    {
        using var request = new HttpRequestMessage(method, $"https://{host}{path}")
        {
            Content = JsonContent.Create(requestBody)
        };
        request.Headers.Add("X-CSRF-TOKEN", token);
        return await client.SendAsync(request);
    }
}
