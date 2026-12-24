using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// The signup of a company attacked from outside and crowded from inside: the link, the form, the sessions and the
/// requests that the signup tests share.
/// </summary>
public abstract class SignupScene
{
    protected const string Password = "galo7verde";

    protected static readonly SignupLimitOptions Limits = new();

    private protected static Task<JsonElement> LinkAsync(TrainingAudienceScenario scenario, object with) => scenario.Send(HttpMethod.Post, "/api/admin/signup/links", Link(with));

    /// <summary>A link that can be made, with what each test changes in it.</summary>
    protected static Dictionary<string, object?> Link(object with)
    {
        var link = new Dictionary<string, object?>
        {
            ["name"] = "Fábrica, turno da manhã",
            ["unitId"] = null,
            ["sectorId"] = null,
            ["rosterOnly"] = false,
            ["instant"] = false,
            ["maxPeople"] = 50,
            ["expiresAt"] = DateTimeOffset.UtcNow.AddDays(30),
            ["isOpen"] = true,
            ["registration"] = "required",
            ["email"] = "none",
            ["phone"] = "none",
            ["picture"] = "optional"
        };
        foreach (var property in with.GetType().GetProperties()) link[property.Name] = property.GetValue(with);
        return link;
    }

    /// <summary>The operation changes the door of the login page, from inside the company.</summary>
    private protected static async Task DoorAsync(TrainingAudienceScenario scenario, object with, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var operation = await scenario.OperationAsync();
        using var response = await PostAsync(operation, "/api/admin/signup/door", Door(with), HttpMethod.Put, scenario.TenantId);
        await ParseAsync(response, expected);
    }

    /// <summary>The door of the login page as the company has it, with what each test changes in it.</summary>
    protected static Dictionary<string, object?> Door(object with)
    {
        var door = new Dictionary<string, object?>
        {
            ["isOpen"] = true,
            ["rosterOnly"] = false,
            ["askPlace"] = true,
            ["registration"] = "required",
            ["email"] = "none",
            ["phone"] = "none",
            ["picture"] = "optional"
        };
        foreach (var property in with.GetType().GetProperties()) door[property.Name] = property.GetValue(with);
        return door;
    }

    protected static object Form(string key, string receipt, string name, string? registration, Guid? unitId = null, Guid? sectorId = null, string? picture = null) =>
        new { key, receipt, name, registration, unitId, sectorId, password = Password, pictureBase64 = picture };

    protected static string Receipt() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>The bytes of a JPEG as the server reads them, with the place it was taken when asked.</summary>
    protected static string Jpeg(int side = 512, bool withPlace = false, int padding = 400)
    {
        var bytes = new List<byte> { 0xFF, 0xD8 };
        if (withPlace) { bytes.AddRange([0xFF, 0xE1, 0x00, 0x0B]); bytes.AddRange("Exif GPS\0"u8.ToArray()); }
        bytes.AddRange([0xFF, 0xC0, 0x00, 0x0B, 0x08, (byte)(side >> 8), (byte)side, (byte)(side >> 8), (byte)side, 0x01, 0x01, 0x11, 0x00]);
        bytes.AddRange([0xFF, 0xDA, 0x00, 0x08, 0x01, 0x01, 0x00, 0x00, 0x3F, 0x00]);
        bytes.AddRange(Enumerable.Range(0, padding).Select(index => (byte)(index % 200)));
        bytes.AddRange([0xFF, 0xD9]);
        return Convert.ToBase64String([.. bytes]);
    }

    protected static HttpClient Visitor(SipatOnlineApiFactory factory, string host = "integration-test.localhost") =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri($"https://{host}"), AllowAutoRedirect = false });

    protected static async Task<HttpClient> SignInAsync(SipatOnlineApiFactory factory, string login, string password, string host = "integration-test.localhost")
    {
        var client = Visitor(factory, host);
        await SendAsync(client, host == "ops.localhost" ? "/api/platform/identity/login" : "/api/identity/login", new LoginRequest(login, password), HttpStatusCode.NoContent);
        return client;
    }

    /// <summary>Someone on their own device.</summary>
    protected static async Task<HttpStatusCode> RegisterAloneAsync(SipatOnlineApiFactory factory, object form)
    {
        using var device = Visitor(factory);
        return await StatusOfAsync(device, "/api/signup/register", form);
    }

    protected static Task<string?> CodeAsync(HttpClient client, object form, HttpStatusCode expected) => CodeAsync(client, "/api/signup/register", form, expected);

    protected static async Task<string?> CodeAsync(HttpClient client, string path, object body, HttpStatusCode expected) =>
        (await SendAsync(client, path, body, expected)).GetProperty("code").GetString();

    protected static async Task<JsonElement> SendAsync(HttpClient client, string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await PostAsync(client, path, body, HttpMethod.Post);
        return await ParseAsync(response, expected);
    }

    protected static async Task<HttpStatusCode> StatusOfAsync(HttpClient client, string path, object body, HttpMethod? method = null)
    {
        using var response = await PostAsync(client, path, body, method ?? HttpMethod.Post);
        return response.StatusCode;
    }

    /// <summary><paramref name="company"/>: the one the operation is in. It goes only with the change, as the page sends it: the token is of the session, and is refused with it.</summary>
    protected static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body, HttpMethod method, Guid? company = null)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        if (company is { } inside) request.Headers.Add("X-Sipat-Company", inside.ToString("D"));
        return await client.SendAsync(request);
    }

    protected static async Task<HttpResponseMessage> DeleteAsync(HttpClient client, string path)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(HttpMethod.Delete, path);
        request.Headers.Add("X-CSRF-TOKEN", token);
        return await client.SendAsync(request);
    }

    protected static async Task<JsonElement> GetAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return await ParseAsync(response, HttpStatusCode.OK);
    }

    protected static async Task<JsonElement> ParseAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: expected {expected}, received {response.StatusCode}: {text}");
        if (text.Length == 0) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    protected static async Task ReadAsync(SipatOnlineApiFactory factory, Func<PlatformDbContext, Task> read)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await read(scope.ServiceProvider.GetRequiredService<PlatformDbContext>());
    }

    protected static Task WriteAsync(SipatOnlineApiFactory factory, Func<PlatformDbContext, Task> write) => ReadAsync(factory, write);
}
