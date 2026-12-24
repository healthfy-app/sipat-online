using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Companies;

/// <summary>
/// Aurora, whose last open day was yesterday: its collaborators and coordinators stay out, its administrators only read,
/// the operation passes. Every write route of a company is refused, except the few written down here with their reason.
/// </summary>
public sealed class ClosedCompanyTests
{
    private const string Password = "SenhaInicial123";
    private const string AdminPassword = "CompanyAdminPassword123";
    private const string ClosedCode = "sipat.company_closed";

    /// <summary>The writes an administrator of a closed company still makes, each with why. A new one is a decision.</summary>
    private static readonly string[] AdministratorWrites =
    [
        // leaving
        "POST /api/identity/logout",
        // the chat; it sends nothing before its notice is accepted
        "POST /api/chat/messages",
        "POST /api/chat/read",
        "POST /api/chat/accept",
        // asking SIPAT Online for help, and going on with what was asked
        "POST /api/admin/help/support",
        "POST /api/admin/help/support/{id:long}/messages",
        "POST /api/admin/help/support/{id:long}/read",
        "POST /api/admin/help/support/{id:long}/close",
        // asking for another SIPAT
        "POST /api/admin/renewals",
    ];

    /// <summary>The writes that answer anyone, signed in or not, as to someone who never signed in: the page's own reports.</summary>
    private static readonly string[] EveryoneWrites =
    [
        "POST /api/client-errors",
        "POST /api/client-vitals",
    ];

    /// <summary>What is not of a company: the operation's panel and the public site, which no company's door stands in front of.</summary>
    private static readonly string[] OutsideTheCompany = ["/api/platform", "/api/site"];

    private static readonly string[] Writes = ["POST", "PUT", "PATCH", "DELETE"];

    private static string Yesterday => Brasilia.Today(TimeProvider.System).AddDays(-1).ToString("yyyy-MM-dd");

    [DockerFact]
    public async Task Collaborator_keeps_only_the_certificates()
    {
        await using var aurora = await Aurora.StartAsync();
        using var ana = await aurora.SignInAsync("aurora-ana", Password);
        await aurora.CloseAsync();

        // the session answers and says the last open day; the certificates are still theirs
        var session = await ReadAsync(await ana.GetAsync("/api/identity/session"));
        Assert.Equal(HttpStatusCode.OK, session.Status);
        Assert.Equal(Yesterday, session.Json.GetProperty("closedUntil").GetString());
        Assert.Equal(HttpStatusCode.OK, (await ana.GetAsync("/api/learning/certificates")).StatusCode);

        // the trainings closed, with the date
        var refusal = await ReadAsync(await ana.GetAsync("/api/learning/home"));
        AssertClosed(refusal);
        Assert.Equal(Yesterday, refusal.Json.GetProperty("accessUntil").GetString());
        Assert.Equal("Empresa Aurora", refusal.Json.GetProperty("company").GetString());
        AssertClosed(await ReadAsync(await ana.GetAsync("/api/learning/tracks")));

        // the position of a video being watched at midnight is refused the same way, and leaving still works
        AssertClosed(await SendAsync(ana, HttpMethod.Put, $"/api/learning/tracks/{Guid.NewGuid()}/lessons/{Guid.NewGuid()}/position", new { positionMilliseconds = 1000 }));
        // the closed page still wears the company's look, and its error reports still go in
        Assert.Equal(HttpStatusCode.OK, (await ana.GetAsync("/api/tenant/branding")).StatusCode);
        AssertNotClosed(await SendAsync(ana, HttpMethod.Post, "/api/client-errors", new { message = "teste" }));
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(ana, HttpMethod.Post, "/api/identity/logout", new { })).Status);

        // the right password still comes in, for the certificates
        using var again = aurora.Client();
        var login = await SendAsync(again, HttpMethod.Post, "/api/identity/login", new LoginRequest("aurora-ana", Password));
        Assert.Equal(HttpStatusCode.NoContent, login.Status);
        Assert.Equal(HttpStatusCode.OK, (await again.GetAsync("/api/identity/session")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await again.GetAsync("/api/learning/certificates")).StatusCode);

        // the wrong password hears what it always heard, from someone not signed in
        using var visitor = aurora.Client();
        var wrong = await SendAsync(visitor, HttpMethod.Post, "/api/identity/login", new LoginRequest("aurora-ana", "SenhaErrada123"));
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.Status);
    }

    [DockerFact]
    public async Task Coordinator_keeps_only_the_certificates_like_a_collaborator()
    {
        await using var aurora = await Aurora.StartAsync();
        using var bruno = await aurora.SignInAsync("aurora-bruno", Password);
        await aurora.CloseAsync();

        Assert.Equal(HttpStatusCode.OK, (await bruno.GetAsync("/api/identity/session")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await bruno.GetAsync("/api/learning/certificates")).StatusCode);
        // the panel of the units is closed to them, the certificates of the others included
        AssertClosed(await ReadAsync(await bruno.GetAsync("/api/admin/learning/participation")));
        AssertClosed(await ReadAsync(await bruno.GetAsync("/api/admin/learning/certificates")));
        using var again = aurora.Client();
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(again, HttpMethod.Post, "/api/identity/login", new LoginRequest("aurora-bruno", Password))).Status);
    }

    [DockerFact]
    public async Task Administrator_reads_overview_certificates_and_zip()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var admin = await aurora.SignInAsync("client-admin", AdminPassword);

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/identity/session")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/learning/participation")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/learning/certificates")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/learning/certificates/people")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/users/participants")).StatusCode);
        // no certificate was given yet: the ZIP answers past the door that there is nothing to put in it
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/admin/learning/certificates/zip")).StatusCode);

        var capabilities = (await ReadAsync(await admin.GetAsync("/api/admin/capabilities"))).Json;
        Assert.True(capabilities.GetProperty("closed").GetBoolean());
        Assert.Equal(Yesterday, capabilities.GetProperty("accessUntil").GetString());
    }

    [DockerFact]
    public async Task Administrator_writes_are_refused()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var admin = await aurora.SignInAsync("client-admin", AdminPassword);

        var refusal = await SendAsync(admin, HttpMethod.Post, "/api/admin/sipats", new { title = "Outro", startsAt = DateTimeOffset.UtcNow, endsAt = DateTimeOffset.UtcNow.AddDays(1) });

        AssertClosed(refusal);
        Assert.Equal(Yesterday, refusal.Json.GetProperty("accessUntil").GetString());
    }

    [DockerFact]
    public async Task Administrator_cannot_play_videos()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var admin = await aurora.SignInAsync("client-admin", AdminPassword);

        // the door refuses by the address, before the training is looked for
        var (track, lesson) = (Guid.NewGuid(), Guid.NewGuid());
        AssertClosed(await SendAsync(admin, HttpMethod.Post, $"/api/learning/tracks/{track}/lessons/{lesson}/playback", new { }));
        AssertClosed(await ReadAsync(await admin.GetAsync("/api/learning/tracks")));
        AssertClosed(await ReadAsync(await admin.GetAsync("/api/learning/home")));
        AssertClosed(await ReadAsync(await admin.GetAsync($"/api/learning/lessons/{lesson}/media")));
    }

    [DockerFact]
    public async Task Administrator_may_log_out_and_chat()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var admin = await aurora.SignInAsync("client-admin", AdminPassword);

        // whatever the chat answers (it may be off for the company), it is not the door that answers
        AssertNotClosed(await SendAsync(admin, HttpMethod.Post, "/api/chat/accept", new { }));
        AssertNotClosed(await SendAsync(admin, HttpMethod.Post, "/api/chat/messages", new { text = "Bom dia", group = (string?)null }));
        AssertNotClosed(await SendAsync(admin, HttpMethod.Post, "/api/chat/read", new { group = (string?)null, messageId = 1 }));
        AssertNotClosed(await SendAsync(admin, HttpMethod.Post, "/api/admin/help/support", new { subject = "Outra SIPAT", text = "Queremos renovar." }));
        AssertNotClosed(await SendAsync(admin, HttpMethod.Post, "/api/admin/help/support/1/messages", new { text = "Bom dia" }));
        // answering the people's own requests is not of a closed company: they are out
        AssertClosed(await SendAsync(admin, HttpMethod.Post, "/api/admin/help/requests/1/messages", new { text = "Bom dia" }));
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Post, "/api/identity/logout", new { })).Status);
    }

    [DockerFact]
    public async Task Operator_inside_the_company_passes()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var operation = await aurora.Host.OperationAsync();

        var answer = await SendAsync(operation, HttpMethod.Post, "/api/admin/sipats",
            new { title = "Da operação", startsAt = DateTimeOffset.UtcNow, endsAt = DateTimeOffset.UtcNow.AddDays(1) },
            ("X-Sipat-Company", aurora.Company.TenantId.ToString("D")));

        AssertNotClosed(answer);
    }

    [DockerFact]
    public async Task Reopening_by_the_operation_counts_as_a_renewal()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var operation = await aurora.Host.OperationAsync();
        var until = Brasilia.Today(TimeProvider.System).AddDays(30).ToString("yyyy-MM-dd");

        await TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"/api/platform/companies/{aurora.Company.TenantId:D}/access",
            new { accessUntil = until, reason = "Pedido da Aurora" });

        var dashboard = (await ReadAsync(await operation.GetAsync("/api/platform/dashboard"))).Json;
        var listed = Assert.Single(dashboard.EnumerateArray(), item => item.GetProperty("id").GetGuid() == aurora.Company.TenantId);
        Assert.Equal(1, listed.GetProperty("renewals").GetInt32());
        // asked for alone, it is the same company: its term and its renewals too
        var alone = (await ReadAsync(await operation.GetAsync($"/api/platform/companies/{aurora.Company.TenantId:D}"))).Json;
        Assert.Equal(listed.GetRawText(), alone.GetRawText());
        var renewals = (await ReadAsync(await operation.GetAsync($"/api/platform/companies/{aurora.Company.TenantId:D}/renewals"))).Json;
        var renewal = Assert.Single(renewals.GetProperty("renewals").EnumerateArray());
        Assert.Equal(("operation", until), (renewal.GetProperty("origin").GetString(), renewal.GetProperty("until").GetString()));
        Assert.EndsWith("· reabertura", renewals.GetProperty("changes")[0].GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    [DockerFact]
    public async Task Signup_and_invites_stop()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var visitor = aurora.Client();

        AssertClosed(await SendAsync(visitor, HttpMethod.Post, "/api/signup/register", new { }));
        AssertClosed(await SendAsync(visitor, HttpMethod.Post, "/api/signup/open", new { }));
        AssertClosed(await ReadAsync(await visitor.GetAsync("/api/signup/available")));
        // the login page still loads, for the administrators
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync("/api/tenant/branding")).StatusCode);
    }

    [DockerFact]
    public async Task Company_without_term_is_untouched()
    {
        await using var aurora = await Aurora.StartAsync();
        using var ana = await aurora.SignInAsync("aurora-ana", Password);

        Assert.Equal(HttpStatusCode.OK, (await ana.GetAsync("/api/identity/session")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ana.GetAsync("/api/learning/tracks")).StatusCode);
        await aurora.Company.CreateAsync("Treinamento novo", new { targets = Array.Empty<object>() });
        var capabilities = (await ReadAsync(await aurora.Company.Admin.GetAsync("/api/admin/capabilities"))).Json;
        Assert.False(capabilities.GetProperty("closed").GetBoolean());
        Assert.Equal(JsonValueKind.Null, capabilities.GetProperty("accessUntil").ValueKind);
    }

    [DockerFact]
    public async Task Inactive_company_is_still_not_found()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var operation = await aurora.Host.OperationAsync();
        await TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"/api/platform/companies/{aurora.Company.TenantId:D}/status", new { isActive = false });

        Assert.Equal(HttpStatusCode.NotFound, (await aurora.Company.Admin.GetAsync("/api/identity/session")).StatusCode);
        using var visitor = aurora.Client();
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/api/signup/available")).StatusCode);
    }

    [DockerFact]
    public async Task Every_company_write_route_is_refused_when_closed()
    {
        await using var aurora = await Aurora.StartAsync();
        await aurora.CloseAsync();
        using var admin = await aurora.SignInAsync("client-admin", AdminPassword);

        var asked = 0;
        var passed = new List<string>();
        foreach (var endpoint in aurora.Host.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
        {
            // every route of the API, the company's own and the shared ones (/api/tenant, /api/help, /api/identity...), but the
            // operation's and the site's
            var pattern = "/" + endpoint.RoutePattern.RawText?.TrimStart('/');
            if (!pattern.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) ||
                OutsideTheCompany.Any(prefix => pattern.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase) || pattern.Equals(prefix, StringComparison.OrdinalIgnoreCase)))
                continue;
            foreach (var method in (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? []).Intersect(Writes))
            {
                // a route written with a slash at the end (MapPost("") in a group) is the same address without it
                var line = $"{method} {pattern.TrimEnd('/')}";
                if (AdministratorWrites.Contains(line) || EveryoneWrites.Contains(line)) continue;
                var path = pattern;
                foreach (var parameter in endpoint.RoutePattern.Parameters)
                    path = path.Replace($"{{{Text(parameter)}}}", parameter.ParameterPolicies.Any(policy => policy.Content is "int" or "long") ? "1" : Guid.NewGuid().ToString("D"));

                var answer = await SendAsync(admin, new HttpMethod(method), path, new { });
                if (answer.Status != HttpStatusCode.Forbidden || Code(answer.Json) != ClosedCode) passed.Add($"{method} {pattern}: {answer.Status}");
                asked++;
            }
        }

        if (passed.Count > 0) Assert.Fail("A closed company let these writes through:\n" + string.Join('\n', passed));
        Assert.True(asked > 100, $"only {asked} writes were asked for");
        // the administrator is still signed in after all of it, and reads
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/identity/session")).StatusCode);

        static string Text(Microsoft.AspNetCore.Routing.Patterns.RoutePatternParameterPart part) =>
            part.Name + string.Concat(part.ParameterPolicies.Select(policy => ":" + policy.Content));
    }

    private static void AssertClosed((HttpStatusCode Status, JsonElement Json) answer)
    {
        Assert.Equal(HttpStatusCode.Forbidden, answer.Status);
        Assert.Equal(ClosedCode, Code(answer.Json));
    }

    private static void AssertNotClosed((HttpStatusCode Status, JsonElement Json) answer) =>
        Assert.False(answer.Status == HttpStatusCode.Forbidden && Code(answer.Json) == ClosedCode, "the door of the closed company answered");

    private static string? Code(JsonElement json) =>
        json.ValueKind == JsonValueKind.Object && json.TryGetProperty("code", out var code) ? code.GetString() : null;

    private static async Task<(HttpStatusCode Status, JsonElement Json)> ReadAsync(HttpResponseMessage response)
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
    private static async Task<(HttpStatusCode Status, JsonElement Json)> SendAsync(
        HttpClient client, HttpMethod method, string path, object body, params (string Name, string Value)[] headers)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        foreach (var (name, value) in headers) request.Headers.Add(name, value);
        return await ReadAsync(await client.SendAsync(request));
    }

    /// <summary>Aurora on the test server, with a collaborator (Ana) and a coordinator (Bruno) of its only unit.</summary>
    private sealed class Aurora : IAsyncDisposable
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
