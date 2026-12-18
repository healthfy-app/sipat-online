using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Infrastructure.Orders;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

/// <summary>
/// A customer who buys again through the common checkout, through the API and the database, with Asaas in memory: the
/// checkout hears only that the CNPJ bought before, Pendentes names the company, and the operation joins the order to it.
/// </summary>
public sealed class JoinOrderApiTests
{
    private const string Entries = "/api/platform/entries";
    private const string Password = "senha-da-ana";
    private const string Cnpj = "98.765.432/0001-98";

    [DockerFact]
    public async Task A_customer_who_buys_again_is_warned_and_the_operation_joins_the_order_to_its_company()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        using var asaas = new AsaasStub();
        await using var source = new SipatOnlineApiFactory(postgres.GetConnectionString());
        await using var factory = source.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SipatOnline:PaymentVault:Key", Convert.ToBase64String(new byte[32]));
            builder.ConfigureServices(services => services.AddHttpClient(nameof(AsaasClient)).ConfigurePrimaryHttpMessageHandler(() => asaas));
        });
        await using (var scope = factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);

        using var site = Client(factory, "localhost");
        using var operation = Client(factory, "ops.localhost");
        await Send(operation, HttpMethod.Post, "/api/platform/identity/login", new LoginRequest("platform-operator", "PlatformPassword123"), HttpStatusCode.NoContent);
        await Send(operation, HttpMethod.Put, "/api/platform/payment-account",
            new { apiKey = AsaasStub.Key, pix = false, boleto = true, card = false, dueInDays = 5, password = "PlatformPassword123" });
        var today = Brasilia.Today(TimeProvider.System);

        // Aurora buys its first SIPAT, creates the password, and the operation lets it in and says it was paid
        var first = await BuyAsync(site, "aurora");
        var firstId = Assert.Single((await Get(operation, Entries)).GetProperty("entries").EnumerateArray()).GetProperty("id").GetGuid();
        await Send(operation, HttpMethod.Put, $"{Entries}/{firstId}/entry", new { entry = "Allowed" });
        await Send(operation, HttpMethod.Put, $"{Entries}/{firstId}/payment", new { payment = "Paid" });
        var aurora = await CompanyAsync(factory, "aurora");

        // the checkout hears only whether the CNPJ bought before, with or without the punctuation
        var known = await Post(site, "/api/site/orders/known-company", new { cnpj = Cnpj });
        Assert.Equal(new[] { "known" }, known.EnumerateObject().Select(property => property.Name));
        Assert.True(known.GetProperty("known").GetBoolean());
        Assert.True((await Post(site, "/api/site/orders/known-company", new { cnpj = "98765432000198" })).GetProperty("known").GetBoolean());
        Assert.False((await Post(site, "/api/site/orders/known-company", new { cnpj = "11.222.333/0001-81" })).GetProperty("known").GetBoolean());

        // it buys again as a new company, and its buyer creates the password of another one: Pendentes names Aurora
        await BuyAsync(site, "aurora-2");
        var lines = (await Get(operation, Entries)).GetProperty("entries").EnumerateArray().ToList();
        var second = lines.Single(line => line.GetProperty("id").GetGuid() != firstId);
        Assert.Equal(JsonValueKind.Null, lines.Single(line => line.GetProperty("id").GetGuid() == firstId).GetProperty("knownCompany").ValueKind);
        Assert.Equal((aurora, "Aurora"), (second.GetProperty("knownCompany").GetProperty("id").GetGuid(), second.GetProperty("knownCompany").GetProperty("name").GetString()));
        var secondId = second.GetProperty("id").GetGuid();
        var made = await CompanyAsync(factory, "aurora-2");

        await Send(operation, HttpMethod.Post, $"{Entries}/{secondId}/join/{Guid.NewGuid()}", new { }, HttpStatusCode.NotFound);
        var joined = await Send(operation, HttpMethod.Post, $"{Entries}/{secondId}/join/{aurora}", new { });
        Assert.Equal((true, aurora, "aurora"), (joined.GetProperty("renewal").GetBoolean(), joined.GetProperty("companyId").GetGuid(), joined.GetProperty("key").GetString()));
        Assert.Equal(JsonValueKind.Null, joined.GetProperty("knownCompany").ValueKind);
        await Send(operation, HttpMethod.Post, $"{Entries}/{secondId}/join/{aurora}", new { }, HttpStatusCode.Conflict);

        // its boleto waits as any renewal does, and once paid Aurora gets thirty days more
        await using (var scope = factory.Services.CreateAsyncScope())
            Assert.Equal(today.AddDays(30), (await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().Tenants.SingleAsync(tenant => tenant.Id == aurora)).AccessUntil);
        await Send(operation, HttpMethod.Put, $"{Entries}/{secondId}/payment", new { payment = "Paid" });

        await using var check = factory.Services.CreateAsyncScope();
        var db = check.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var company = await db.Tenants.SingleAsync(tenant => tenant.Id == aurora);
        Assert.Equal((today.AddDays(60), true), (company.AccessUntil, company.IsActive));
        // the company the order opened is still there, off, and its history says which one took its place
        Assert.False((await db.Tenants.SingleAsync(tenant => tenant.Id == made)).IsActive);
        var record = await db.AuditEntries.SingleAsync(entry => entry.Action == "tenant.joined");
        Assert.Equal(((Guid?)made, aurora.ToString("D")), (record.TenantId, record.SubjectId));
        Assert.Equal(first, (await db.SiteOrders.SingleAsync(order => order.Id == firstId)).Key);
        var renewal = await db.SiteOrders.SingleAsync(order => order.Id == secondId);
        Assert.Equal(((Guid?)aurora, (Guid?)aurora), (renewal.RenewsCompanyId, renewal.OpenedCompanyId));
    }

    /// <summary>A boleto of the Ouro plan for Aurora's CNPJ at this address, and the password of its portal; gives the address.</summary>
    private static async Task<string> BuyAsync(HttpClient site, string key)
    {
        var order = await Post(site, "/api/site/orders", new
        {
            request = Guid.NewGuid(),
            plan = "Ouro",
            people = 120,
            value = 1472,
            cnpj = Cnpj,
            company = "Aurora",
            key,
            name = "Ana Lima",
            email = $"ana@{key}.test",
            phone = "(11) 98888-7777",
            method = "boleto",
        });
        await Post(site, "/api/site/orders/activate", new { ticket = order.GetProperty("ticket").GetString(), password = Password });
        return key;
    }

    private static async Task<Guid> CompanyAsync(WebApplicationFactory<Program> factory, string key)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().Tenants.Where(tenant => tenant.Key == key).Select(tenant => tenant.Id).SingleAsync();
    }

    private static HttpClient Client(WebApplicationFactory<Program> factory, string host) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri($"https://{host}"), AllowAutoRedirect = false });

    private static async Task<JsonElement> Get(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return await Read(response, path, HttpStatusCode.OK);
    }

    private static async Task<JsonElement> Post(HttpClient client, string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await client.PostAsJsonAsync(path, body);
        return await Read(response, path, expected);
    }

    private static async Task<JsonElement> Send(HttpClient client, HttpMethod method, string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken);
        using var response = await client.SendAsync(request);
        return await Read(response, path, expected);
    }

    private static async Task<JsonElement> Read(HttpResponseMessage response, string path, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{path}: expected {expected}, received {response.StatusCode}: {text}");
        if (string.IsNullOrWhiteSpace(text)) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }
}
