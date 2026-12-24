using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Companies;

/// <summary>
/// Aurora, a company whose last open day was yesterday, and the requests that its tests share.
/// </summary>
public abstract class ClosedCompanyScene
{
    protected const string AdminPassword = "CompanyAdminPassword123";

    protected const string ClosedCode = "sipat.company_closed";

    protected static string Yesterday => Brasilia.Today(TimeProvider.System).AddDays(-1).ToString("yyyy-MM-dd");

    protected static void AssertClosed((HttpStatusCode Status, JsonElement Json) answer)
    {
        Assert.Equal(HttpStatusCode.Forbidden, answer.Status);
        Assert.Equal(ClosedCode, Code(answer.Json));
    }

    protected static void AssertNotClosed((HttpStatusCode Status, JsonElement Json) answer) =>
        Assert.False(answer.Status == HttpStatusCode.Forbidden && Code(answer.Json) == ClosedCode, "the door of the closed company answered");

    protected static string? Code(JsonElement json) =>
        json.ValueKind == JsonValueKind.Object && json.TryGetProperty("code", out var code) ? code.GetString() : null;

    protected static async Task<(HttpStatusCode Status, JsonElement Json)> ReadAsync(HttpResponseMessage response)
    {
        using (response)
        {
            var text = await response.Content.ReadAsStringAsync();
            if (text.Length == 0 || response.Content.Headers.ContentType?.MediaType?.Contains("json") != true) return (response.StatusCode, default);
            using var json = JsonDocument.Parse(text);
            return (response.StatusCode, json.RootElement.Clone());
        }
    }

    /// <summary>A write as the page sends it, with the antiforgery token, and whatever it answers.</summary>
    protected static async Task<(HttpStatusCode Status, JsonElement Json)> SendAsync(
        HttpClient client, HttpMethod method, string path, object body, params (string Name, string Value)[] headers)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        foreach (var (name, value) in headers) request.Headers.Add(name, value);
        return await ReadAsync(await client.SendAsync(request));
    }

    /// <summary>Aurora on the test server, with a collaborator (Ana) and a coordinator (Bruno) of its only unit.</summary>
    private protected sealed class Aurora : IAsyncDisposable
    {
        private Aurora(TrainingAudienceScenario host, TrainingAudienceScenario company)
        {
            Host = host;
            Company = company;
        }

        /// <summary>The company the server starts with; it owns the server and the database.</summary>
        public TrainingAudienceScenario Host { get; }

        /// <summary>Aurora, with its administrator signed in.</summary>
        public TrainingAudienceScenario Company { get; }

        public static async Task<Aurora> StartAsync()
        {
            var host = await TrainingAudienceScenario.StartAsync();
            var company = await host.OtherCompanyAsync("aurora", "Empresa Aurora");
            var unit = await company.UnitAsync("Matriz");
            await company.PersonAsync("aurora-ana", unit);
            var bruno = await company.PersonAsync("aurora-bruno", unit);
            await company.Send(HttpMethod.Put, $"/api/admin/users/{bruno:D}/coordination", new { unitIds = new[] { unit } });
            return new Aurora(host, company);
        }

        /// <summary>The operation puts Aurora's last open day on yesterday.</summary>
        public async Task CloseAsync()
        {
            using var operation = await Host.OperationAsync();
            await TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"/api/platform/companies/{Company.TenantId:D}/access",
                new { accessUntil = Yesterday, reason = "teste" });
        }

        public HttpClient Client() =>
            Host.Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://aurora.localhost"), AllowAutoRedirect = false });

        public async Task<HttpClient> SignInAsync(string login, string password)
        {
            var client = Client();
            var answer = await SendAsync(client, HttpMethod.Post, "/api/identity/login", new LoginRequest(login, password));
            Assert.Equal(HttpStatusCode.NoContent, answer.Status);
            return client;
        }

        public async ValueTask DisposeAsync()
        {
            await Company.DisposeAsync();
            await Host.DisposeAsync();
        }
    }
}
