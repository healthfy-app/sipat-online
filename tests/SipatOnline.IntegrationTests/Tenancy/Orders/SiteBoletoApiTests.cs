using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.IntegrationTests.Tenancy.Payments;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders.Boletos;
using SipatOnline.Tenancy.Infrastructure.Orders;

namespace SipatOnline.IntegrationTests.Tenancy.Orders;

/// <summary>
/// A purchase by boleto through the API and the database, with Asaas in memory: the company is made before the payment, and
/// the operation opens and closes its door without a word on the money.
/// </summary>
public sealed class SiteBoletoApiTests
{
    private const string Entries = "/api/platform/entries";
    private const string Account = "/api/platform/payment-account";
    private const string Password = "senha-da-ana";

    [DockerFact]
    public async Task The_operation_lets_a_company_in_before_its_boleto_is_paid_and_the_payment_is_a_matter_apart()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        using var asaas = new AsaasStub();
        await using var source = new SipatOnlineApiFactory(postgres.ConnectionString);
        await using var factory = source.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SipatOnline:PaymentVault:Key", Convert.ToBase64String(new byte[32]));
            builder.ConfigureServices(services => services.AddHttpClient(nameof(AsaasClient)).ConfigurePrimaryHttpMessageHandler(() => asaas));
        });
        await using (var scope = factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);

        using var site = Client(factory, "localhost");
        using var operation = Client(factory, "ops.localhost");
        using var portal = Client(factory, "boa-safra.localhost");
        await Send(operation, HttpMethod.Post, "/api/platform/identity/login", new LoginRequest("platform-operator", "PlatformPassword123"), HttpStatusCode.NoContent);

        // nothing is charged until the operation connects the account with its password, by the ways it chose
        Assert.False((await Get(site, "/api/site/payments")).GetProperty("on").GetBoolean());
        var account = new { apiKey = AsaasStub.Key, pix = false, boleto = true, card = false, dueInDays = 5, password = "PlatformPassword123" };
        await Send(operation, HttpMethod.Put, Account, account with { password = "outra" }, HttpStatusCode.BadRequest);
        await Send(operation, HttpMethod.Put, Account, account with { apiKey = "$aact_hmlg_outra-chave" }, HttpStatusCode.BadRequest);
        var connected = await Send(operation, HttpMethod.Put, Account, account);
        Assert.Equal((true, true, "este", 5), (connected.GetProperty("connected").GetBoolean(), connected.GetProperty("test").GetBoolean(),
            connected.GetProperty("keyEnd").GetString(), connected.GetProperty("ways").GetProperty("dueInDays").GetInt32()));
        Assert.Equal("Approved", connected.GetProperty("standing").GetProperty("approval").GetString());
        Assert.DoesNotContain(AsaasStub.Key, connected.GetRawText(), StringComparison.Ordinal);
        var state = await Get(site, "/api/site/payments");
        Assert.Equal((true, false, true), (state.GetProperty("on").GetBoolean(), state.GetProperty("pix").GetBoolean(), state.GetProperty("boleto").GetBoolean()));

        // the buyer gets the line, the file and, before paying anything, the password of the portal
        var order = await Post(site, "/api/site/orders", new
        {
            request = Guid.NewGuid(),
            plan = "Ouro",
            people = 120,
            value = 1472,
            cnpj = "98765432000198",
            company = "Boa Safra",
            key = "boa-safra",
            name = "Ana Lima",
            email = "ana@boasafra.com.br",
            phone = "(11) 98888-7777",
            method = "boleto",
        });
        var ticket = order.GetProperty("ticket").GetString();
        Assert.Equal(("Pending", "Boleto", "Waiting", false), Standing(order));
        Assert.Equal((AsaasStub.Line, 44), (order.GetProperty("boleto").GetProperty("line").GetString(), order.GetProperty("boleto").GetProperty("bars").GetString()!.Length));
        using (var file = await site.PostAsJsonAsync("/api/site/orders/boleto", new { ticket }))
        {
            Assert.Equal((HttpStatusCode.OK, "application/pdf"), (file.StatusCode, file.Content.Headers.ContentType?.MediaType));
            Assert.Equal(AsaasStub.File, await file.Content.ReadAsByteArrayAsync());
        }

        Assert.Equal(("Pending", "Boleto", "Waiting", true), Standing(await Post(site, "/api/site/orders/activate", new { ticket, password = Password })));
        await Post(site, "/api/site/orders/activate", new { ticket, password = Password }, HttpStatusCode.Conflict);
        Assert.Equal(HttpStatusCode.NotFound, await SignIn(portal));

        // the operation finds it at the door and lets it in: it goes on owing the boleto, also in the finance
        Assert.Equal(1, (await Get(operation, $"{Entries}/waiting")).GetProperty("waiting").GetInt32());
        var line = await OnlyEntryAsync(operation);
        Assert.Equal(("Waiting", "Pending", true, false), Line(line));
        var id = line.GetProperty("id").GetGuid();
        Assert.Equal(("Allowed", "Pending", true, false), Line(await Send(operation, HttpMethod.Put, $"{Entries}/{id}/entry", new { entry = "Allowed" })));
        Assert.Equal(HttpStatusCode.NoContent, await SignIn(portal));
        Assert.Equal(0, (await Get(operation, $"{Entries}/waiting")).GetProperty("waiting").GetInt32());
        var due = order.GetProperty("boleto").GetProperty("dueOn").GetDateTime();
        Assert.Equal(1472m, (await Get(operation, $"/api/platform/finance?year={due.Year}")).GetProperty("totals").GetProperty("toReceive").GetDecimal());

        // nobody in a company reads or moves the door, not even from inside it
        Assert.Equal(HttpStatusCode.NotFound, (await portal.GetAsync(Entries)).StatusCode);
        await Send(portal, HttpMethod.Put, $"{Entries}/{id}/payment", new { payment = "Paid" }, HttpStatusCode.NotFound);

        // the door closes and opens again, from its own screen or from the one of the companies
        await Send(operation, HttpMethod.Put, $"{Entries}/{id}/entry", new { entry = "Blocked" });
        Assert.Equal(HttpStatusCode.NotFound, (await portal.GetAsync("/api/identity/antiforgery")).StatusCode);
        Assert.Equal("Blocked", (await Post(site, "/api/site/orders/status", new { ticket, check = false })).GetProperty("entry").GetString());
        var company = await CompanyAsync(factory);
        await Send(operation, HttpMethod.Put, $"/api/platform/companies/{company}/status", new { isActive = true });
        Assert.Equal(("Allowed", "Pending", true, false), Line(await OnlyEntryAsync(operation)));
        Assert.Equal(HttpStatusCode.NoContent, await SignIn(portal));

        // the operation says it was paid, changes its mind, and at last the bank tells it
        Assert.Equal(("Allowed", "Paid", true, true), Line(await Send(operation, HttpMethod.Put, $"{Entries}/{id}/payment", new { payment = "Paid" })));
        Assert.Equal(("Allowed", "Pending", true, false), Line(await Send(operation, HttpMethod.Put, $"{Entries}/{id}/payment", new { payment = "Pending" })));
        asaas.Only["status"] = "RECEIVED";
        await using (var scope = factory.Services.CreateAsyncScope())
            Assert.Equal(1, (await scope.ServiceProvider.GetRequiredService<IUseCase<SettleWaitingBoletosCommand, int>>()
                .HandleAsync(new SettleWaitingBoletosCommand(TimeSpan.FromDays(7), 10), CancellationToken.None)).Value);
        Assert.Equal(("Allowed", "Paid", true, false), Line(await OnlyEntryAsync(operation)));
        await Send(operation, HttpMethod.Put, $"{Entries}/{id}/payment", new { payment = "Pending" }, HttpStatusCode.Conflict);

        await using var check = factory.Services.CreateAsyncScope();
        var db = check.ServiceProvider.GetRequiredService<PlatformDbContext>();
        // what was done on the screen of the companies is in the history of the company
        Assert.Equal(["order.entry.allowed", "order.entry.blocked", "order.payment.paid", "order.payment.pending"],
            await db.AuditEntries.Where(entry => entry.SubjectType == "site_order").OrderBy(entry => entry.OccurredAt).Select(entry => entry.Action).ToArrayAsync());
        // the first time it came in is kept: closed and open again since, the order still has that moment
        var bought = await db.SiteOrders.SingleAsync();
        Assert.True(bought.LetInAt < bought.EntryAt, $"{bought.LetInAt:O} {bought.EntryAt:O}");
        // one e-mail of each kind, however many times the door opened and the order was said to be paid
        Assert.Equal(new[] { SiteMailKind.OrderPaid, SiteMailKind.OrderSold, SiteMailKind.PortalOpened, SiteMailKind.BoletoIssued, SiteMailKind.EntryRequested }.Select(kind => (int)kind),
            await db.SiteMails.OrderBy(mail => mail.Kind).Select(mail => mail.Kind).ToArrayAsync());
    }

    private static (string?, string?, string?, bool) Standing(JsonElement order) => (order.GetProperty("status").GetString(), order.GetProperty("method").GetString(),
        order.GetProperty("entry").GetString(), order.GetProperty("opened").GetBoolean());

    private static (string?, string?, bool, bool) Line(JsonElement line) => (line.GetProperty("entry").GetString(), line.GetProperty("payment").GetString(),
        line.GetProperty("companyId").ValueKind == JsonValueKind.String, line.GetProperty("paidByHand").GetBoolean());

    private static async Task<JsonElement> OnlyEntryAsync(HttpClient operation) =>
        Assert.Single((await Get(operation, Entries)).GetProperty("entries").EnumerateArray());

    private static async Task<Guid> CompanyAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().Tenants.Where(tenant => tenant.Key == "boa-safra").Select(tenant => tenant.Id).SingleAsync();
    }

    /// <summary>The buyer at the door of the portal: let in, or told that there is no such company.</summary>
    private static async Task<HttpStatusCode> SignIn(HttpClient portal)
    {
        using var door = await portal.GetAsync("/api/identity/antiforgery");
        if (!door.IsSuccessStatusCode) return door.StatusCode;
        using var login = new HttpRequestMessage(HttpMethod.Post, "/api/identity/login") { Content = JsonContent.Create(new LoginRequest("ana@boasafra.com.br", Password)) };
        login.Headers.Add("X-CSRF-TOKEN", (await door.Content.ReadFromJsonAsync<AntiforgeryTokenResponse>())!.RequestToken);
        using var answer = await portal.SendAsync(login);
        return answer.StatusCode;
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
