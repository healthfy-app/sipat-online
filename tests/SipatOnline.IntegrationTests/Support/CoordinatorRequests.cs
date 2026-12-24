using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SipatOnline.Api.Middleware;
using SipatOnline.Identity.Endpoints.Sessions;

namespace SipatOnline.IntegrationTests.Support;

/// <summary>How the coordinator scenario talks to the API: the requests with their antiforgery and the bodies it sends.</summary>
internal abstract class CoordinatorRequests
{
    /// <param name="company">The company the operation is inside of, at its own address.</param>
    public static async Task<JsonElement> SendAsync(HttpClient client, HttpMethod method, string path, object? body, HttpStatusCode expected = HttpStatusCode.OK, Guid? company = null)
    {
        using var response = await RespondAsync(client, method, path, body, company);
        return await ReadAsync(response, $"{method} {path}", expected);
    }

    public static async Task<HttpResponseMessage> RespondAsync(HttpClient client, HttpMethod method, string path, object? body, Guid? company = null)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body ?? new { }) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        if (company is { } id) request.Headers.Add(PlatformCompanyContextMiddleware.HeaderName, id.ToString());
        return await client.SendAsync(request);
    }

    public static Dictionary<string, object?> SignupLink(string name, Guid? unit, bool instant = false, bool rosterOnly = false) => new()
    {
        ["name"] = name,
        ["unitId"] = unit,
        ["sectorId"] = null,
        ["rosterOnly"] = rosterOnly,
        ["instant"] = instant,
        ["maxPeople"] = 50,
        ["expiresAt"] = DateTimeOffset.UtcNow.AddDays(30),
        ["isOpen"] = true,
        ["registration"] = "required",
        ["email"] = "none",
        ["phone"] = "none",
        ["picture"] = "optional"
    };

    public static object Quiz(string title) => new
    {
        title,
        gameType = "Quiz",
        questions = new[] { new { text = "Usar o capacete é obrigatório?", options = new[] { "Sim", "Não" }, correctIndex = 0 } }
    };

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response, string what, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{what}: expected {expected}, received {response.StatusCode}: {text}");
        if (text.Length == 0 || response.Content.Headers.ContentType?.MediaType?.Contains("json") != true) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }
}
