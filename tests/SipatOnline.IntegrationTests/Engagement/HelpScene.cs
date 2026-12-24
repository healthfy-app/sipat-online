using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Engagement;

/// <summary>
/// The addresses of the help, and the sign-in and requests that the help tests share.
/// </summary>
public abstract class HelpScene
{
    protected const string Mine = "/api/help/requests";

    protected const string Desk = "/api/admin/help/requests";

    protected const string Support = "/api/admin/help/support";

    protected const string Operation = "/api/platform/help/requests";

    protected const string Faq = "/api/platform/help/faq";

    protected static async Task<HttpClient> SignInAsync(SipatOnlineApiFactory factory, string login, string password = "SenhaInicial123", string host = "integration-test.localhost")
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri($"https://{host}"), AllowAutoRedirect = false });
        await SendAsync(client, host == "ops.localhost" ? "/api/platform/identity/login" : "/api/identity/login",
            new LoginRequest(login, password), expected: HttpStatusCode.NoContent);
        return client;
    }

    protected static async Task<JsonElement> GetAsync(HttpClient client, string path, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var request = Message(client, HttpMethod.Get, path);
        using var response = await client.SendAsync(request);
        return await ReadAsync(response, expected);
    }

    protected static async Task<JsonElement> SendAsync(HttpClient client, string path, object body, HttpMethod? method = null, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = Message(client, method ?? HttpMethod.Post, path);
        request.Content = JsonContent.Create(body);
        request.Headers.Add("X-CSRF-TOKEN", token);
        using var response = await client.SendAsync(request);
        return await ReadAsync(response, expected);
    }

    /// <summary>The operation calls a company's routes saying which company it is in.</summary>
    protected static HttpRequestMessage Message(HttpClient client, HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        if (client.BaseAddress!.Host == "ops.localhost" && path.StartsWith("/api/admin/", StringComparison.Ordinal))
            request.Headers.Add("X-Sipat-Company", SipatOnlineApiFactory.DefaultTenantId.ToString("D"));
        return request;
    }

    protected static async Task<string?> CodeAsync(HttpClient client, string path, object body, HttpStatusCode expected) =>
        (await SendAsync(client, path, body, expected: expected)).GetProperty("code").GetString();

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: expected {expected}, received {response.StatusCode}: {text}");
        if (text.Length == 0) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }
}
