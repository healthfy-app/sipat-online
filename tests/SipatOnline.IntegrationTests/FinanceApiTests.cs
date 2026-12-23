using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Api.Middleware;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Provisioning;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

/// <summary>The operation's finance on a real database: a sale by hand goes in, is corrected and comes out, and no company reads it.</summary>
public sealed class FinanceApiTests
{
    private const string Finance = "/api/platform/finance";

    [DockerFact]
    public async Task The_operation_writes_corrects_and_removes_a_sale_and_no_company_reads_the_finance()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.GetConnectionString());
        await using (var scope = factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);

        using var operation = Client(factory, "ops.localhost");
        await Send(operation, HttpMethod.Post, "/api/platform/identity/login", new LoginRequest("platform-operator", "PlatformPassword123"), HttpStatusCode.NoContent);
        await Send(operation, HttpMethod.Post, "/api/platform/companies",
            new CreateTenantRequest("acme-caixa", "Acme Caixa", "caixa-admin", "Admin Acme", "AdminPassword123", "Prata"), HttpStatusCode.Created);

        // nothing sold yet: the company is there, on its plan, with no sale
        var report = await Get(operation, Finance);
        var companyId = Company(report, "Acme Caixa").GetProperty("id").GetGuid();
        Assert.Equal("Prata", Company(report, "Acme Caixa").GetProperty("plan").GetString());
        Assert.Equal(0, report.GetProperty("totals").GetProperty("sales").GetInt32());
        Assert.Equal(12, report.GetProperty("months").GetArrayLength());
        Assert.Equal(13, report.GetProperty("forecast").GetProperty("months").GetArrayLength());
        Assert.Equal(671m, report.GetProperty("prices")[0].GetProperty("values").GetProperty("Prata").GetDecimal());
        var today = report.GetProperty("today").GetString()!;
        var year = report.GetProperty("year").GetInt32();

        // a sale that is no sale is refused, and one for a company there is not
        var sale = new { companyId, value = 1250.50m, people = 120, day = today, received = true, note = (string?)" Fechada por telefone " };
        var refused = await Send(operation, HttpMethod.Post, $"{Finance}/sales", sale with { value = 0m }, HttpStatusCode.BadRequest);
        Assert.Equal("finance.sale.value.invalid", refused.GetProperty("code").GetString());
        await Send(operation, HttpMethod.Post, $"{Finance}/sales", sale with { companyId = Guid.NewGuid() }, HttpStatusCode.NotFound);

        // written down: it is in the year, in the company's line and, a year ahead, in what is expected
        var saleId = (await Send(operation, HttpMethod.Post, $"{Finance}/sales", sale)).GetProperty("id").GetGuid();
        report = await Get(operation, $"{Finance}?year={year}");
        Assert.Equal(1250.50m, report.GetProperty("totals").GetProperty("received").GetDecimal());
        Assert.Equal(1, report.GetProperty("totals").GetProperty("companies").GetInt32());
        var company = Company(report, "Acme Caixa");
        Assert.Equal((120, 1250.50m, 1364m), (company.GetProperty("people").GetInt32(), company.GetProperty("received").GetDecimal(), company.GetProperty("sitePrice").GetDecimal()));
        var line = Assert.Single(company.GetProperty("sales").EnumerateArray());
        Assert.Equal((saleId, "Direct", today, true, "Fechada por telefone"), (line.GetProperty("id").GetGuid(), line.GetProperty("origin").GetString(),
            line.GetProperty("day").GetString(), line.GetProperty("received").GetBoolean(), line.GetProperty("note").GetString()));
        var renewal = Assert.Single(report.GetProperty("forecast").GetProperty("renewals").EnumerateArray());
        Assert.Equal(DateOnly.Parse(today, CultureInfo.InvariantCulture).AddYears(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), renewal.GetProperty("day").GetString());
        Assert.Equal((1250.50m, 1364m), (renewal.GetProperty("amount").GetProperty("sameValue").GetDecimal(), renewal.GetProperty("amount").GetProperty("sitePrice").GetDecimal()));

        // a demonstration is no client: it leaves with its sale, and both come back when it stops being one
        var demo = $"/api/platform/companies/{companyId}/demo";
        await Send(operation, HttpMethod.Put, demo, new { isDemo = true }, HttpStatusCode.OK);
        report = await Get(operation, Finance);
        Assert.DoesNotContain(report.GetProperty("companies").EnumerateArray(), item => item.GetProperty("name").GetString() == "Acme Caixa");
        Assert.Equal(0, report.GetProperty("totals").GetProperty("sales").GetInt32());
        Assert.Empty((await Get(operation, "/api/platform/site-orders")).EnumerateArray());
        await Send(operation, HttpMethod.Put, demo, new { isDemo = false }, HttpStatusCode.OK);
        Assert.Equal(1, (await Get(operation, Finance)).GetProperty("totals").GetProperty("sales").GetInt32());

        // the finance is the operation's alone. On a company's address the routes of the operation do not even exist, so its
        // administrator finds nothing there; and the operation working inside a company is refused
        using var admin = Client(factory, "acme-caixa.localhost");
        await Send(admin, HttpMethod.Post, "/api/identity/login", new LoginRequest("caixa-admin", "AdminPassword123"), HttpStatusCode.NoContent);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(Finance)).StatusCode);
        await Send(admin, HttpMethod.Put, $"{Finance}/sales/{saleId}", sale with { value = 1m }, HttpStatusCode.NotFound);
        await Send(admin, HttpMethod.Delete, $"{Finance}/sales/{saleId}", new { }, HttpStatusCode.NotFound);
        using (var inside = new HttpRequestMessage(HttpMethod.Get, Finance))
        {
            inside.Headers.Add(PlatformCompanyContextMiddleware.HeaderName, companyId.ToString());
            Assert.Equal(HttpStatusCode.Forbidden, (await operation.SendAsync(inside)).StatusCode);
        }

        // corrected: the value changes and the money has not come in after all
        await Send(operation, HttpMethod.Put, $"{Finance}/sales/{saleId}", sale with { value = 1400m, people = 150, received = false, note = (string?)null }, HttpStatusCode.NoContent);
        report = await Get(operation, Finance);
        Assert.Equal((0m, 1400m), (report.GetProperty("totals").GetProperty("received").GetDecimal(), report.GetProperty("totals").GetProperty("toReceive").GetDecimal()));
        line = Assert.Single(Company(report, "Acme Caixa").GetProperty("sales").EnumerateArray());
        Assert.Equal((150, false, JsonValueKind.Null), (line.GetProperty("people").GetInt32(), line.GetProperty("received").GetBoolean(), line.GetProperty("note").ValueKind));

        // taken away: once, and then it is not there
        await Send(operation, HttpMethod.Delete, $"{Finance}/sales/{saleId}", new { }, HttpStatusCode.NoContent);
        await Send(operation, HttpMethod.Delete, $"{Finance}/sales/{saleId}", new { }, HttpStatusCode.NotFound);
        report = await Get(operation, Finance);
        Assert.Equal(0, report.GetProperty("totals").GetProperty("sales").GetInt32());
        Assert.Empty(Company(report, "Acme Caixa").GetProperty("sales").EnumerateArray());

        // who wrote, corrected and removed stays on record, under no company
        await using var audit = factory.Services.CreateAsyncScope();
        var actions = audit.ServiceProvider.GetRequiredService<PlatformDbContext>().AuditEntries
            .Where(entry => entry.SubjectType == "direct_sale")
            .OrderBy(entry => entry.OccurredAt)
            .Select(entry => new { entry.Action, entry.TenantId, entry.SubjectId })
            .ToList();
        Assert.Equal(new[] { "finance.sale.registered", "finance.sale.changed", "finance.sale.removed" }, actions.Select(entry => entry.Action));
        Assert.All(actions, entry => Assert.Equal(((Guid?)null, saleId.ToString("D")), (entry.TenantId, entry.SubjectId)));
    }

    private static JsonElement Company(JsonElement report, string name) =>
        Assert.Single(report.GetProperty("companies").EnumerateArray(), item => item.GetProperty("name").GetString() == name);

    private static HttpClient Client(SipatOnlineApiFactory factory, string host) =>
        factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"https://{host}"),
            AllowAutoRedirect = false
        });

    private static async Task<JsonElement> Get(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.Clone();
    }

    private static async Task<JsonElement> Send(HttpClient client, HttpMethod method, string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        using var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{path}: expected {expected}, received {response.StatusCode}: {text}");
        if (string.IsNullOrWhiteSpace(text)) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }
}
