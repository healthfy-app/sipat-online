using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Infrastructure.Mail;
using SipatOnline.Tenancy.Infrastructure.Orders;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

/// <summary>
/// Another SIPAT bought from the panel, through the API and the database, with Asaas in memory: the administrator's ticket,
/// the checkout, the payment, and the same company open for thirty days more, with no other company made.
/// </summary>
public sealed class RenewalApiTests
{
    private const string Token = "um-token-de-aviso";

    private static readonly PaymentAccount Account = new(AsaasStub.Key, Token, DateTimeOffset.UtcNow, new PaymentWays(Pix: true, Boleto: false, Card: false, 5));

    [DockerFact]
    public async Task A_paid_renewal_reopens_the_same_company_for_thirty_days()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        using var asaas = new AsaasStub();
        await using var source = new SipatOnlineApiFactory(postgres.GetConnectionString());
        await using var factory = WithAsaas(source, asaas);
        var today = Brasilia.Today(TimeProvider.System);
        int companies;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<IPaymentAccountStore>().SaveAsync(Account, CancellationToken.None);
            // the company closed yesterday, on the Prata plan for 50 people
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var company = await db.Tenants.SingleAsync(tenant => tenant.Id == SipatOnlineApiFactory.DefaultTenantId);
            (company.AccessUntil, company.Plan, company.MaxPeople) = (today.AddDays(-1), (int)CompanyPlan.Prata, 50);
            await db.SaveChangesAsync();
            companies = await db.Tenants.CountAsync();
        }

        // the administrator of the closed company still asks for another SIPAT
        using var admin = await SignInAsync(factory);
        var url = (await TrainingAudienceScenario.SendAs(admin, HttpMethod.Post, "/api/admin/renewals", new { })).GetProperty("url").GetString()!;
        const string page = "https://localhost/contratar#renovar=";
        Assert.StartsWith(page, url, StringComparison.Ordinal);
        var ticket = Uri.UnescapeDataString(url[page.Length..]);

        using var site = Client(factory, "https://localhost");
        var checkout = await Post(site, "/api/site/orders/renewal", new { ticket });
        Assert.Equal(new[] { "cnpj", "company", "email", "key", "name", "prices" }, checkout.EnumerateObject().Select(property => property.Name).Order());
        // the resale table goes only to a company of a partner
        Assert.Equal(JsonValueKind.Null, checkout.GetProperty("prices").ValueKind);
        Assert.Equal("integration-test", checkout.GetProperty("key").GetString());
        // it never bought on the site: the checkout starts from the administrator who asked, with no CNPJ
        Assert.Equal((JsonValueKind.Null, "Integration Administrator"), (checkout.GetProperty("cnpj").ValueKind, checkout.GetProperty("name").GetString()));

        // the address in use is the point, and the one the page sends is not taken
        var order = await Post(site, "/api/site/orders", new
        {
            request = Guid.NewGuid(),
            plan = "Ouro",
            people = 120,
            value = 1472,
            cnpj = "98765432000198",
            company = "Outro nome",
            key = "outro-endereco",
            name = "Ana Lima",
            email = "ana@aurora.test",
            phone = "(11) 98888-7777",
            method = "pix",
            renewalTicket = ticket,
        });
        Assert.Equal(("integration-test", true, true), (order.GetProperty("key").GetString(), order.GetProperty("renewal").GetBoolean(), order.GetProperty("opened").GetBoolean()));
        var orderTicket = order.GetProperty("ticket").GetString();

        var charge = Assert.Single(asaas.Payments.Keys);
        asaas.Payments[charge]["status"] = "RECEIVED";
        Assert.Equal(HttpStatusCode.OK, await Notice(site, charge));
        Assert.Equal(HttpStatusCode.OK, await Notice(site, charge));
        var paid = await Post(site, "/api/site/orders/status", new { ticket = orderTicket, check = false });
        Assert.Equal("Active", paid.GetProperty("status").GetString());
        // the page says the new last day, written aaaa-mm-dd
        Assert.Equal(today.AddDays(30).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), paid.GetProperty("renewedUntil").GetString());
        // there is no password to create: the buyer comes in with the one they have
        await Post(site, "/api/site/orders/activate", new { ticket = orderTicket, password = "senha-da-ana" }, HttpStatusCode.Conflict);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            Assert.Equal(companies, await db.Tenants.CountAsync());
            Assert.False(await db.Tenants.AnyAsync(tenant => tenant.Key == "outro-endereco"));
            var company = await db.Tenants.SingleAsync(tenant => tenant.Id == SipatOnlineApiFactory.DefaultTenantId);
            Assert.Equal((today.AddDays(30), (int)CompanyPlan.Ouro, (int?)150, true), (company.AccessUntil, company.Plan, company.MaxPeople, company.IsActive));
            var kept = await db.SiteOrders.SingleAsync();
            Assert.Equal((SipatOnlineApiFactory.DefaultTenantId, SipatOnlineApiFactory.DefaultTenantId), (kept.RenewsCompanyId, kept.OpenedCompanyId));
            Assert.Equal((today.AddDays(-1), (int)CompanyPlan.Prata, 50), (kept.PreviousAccessUntil, kept.PreviousPlan, kept.PreviousPeople));
        }

        // the last buyer now fills in the next checkout
        var again = await Post(site, "/api/site/orders/renewal", new { ticket });
        Assert.Equal(("98765432000198", "Ana Lima", "ana@aurora.test"),
            (again.GetProperty("cnpj").GetString(), again.GetProperty("name").GetString(), again.GetProperty("email").GetString()));
    }

    [DockerFact]
    public async Task A_foreign_or_expired_ticket_is_refused()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        using var asaas = new AsaasStub();
        await using var source = new SipatOnlineApiFactory(postgres.GetConnectionString());
        await using var factory = WithAsaas(source, asaas);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<IPaymentAccountStore>().SaveAsync(Account, CancellationToken.None);
        }

        var protection = factory.Services.GetRequiredService<IDataProtectionProvider>();
        var company = SipatOnlineApiFactory.DefaultTenantId;
        string[] refused =
        [
            "nao-e-um-bilhete",
            // the ticket of an order is sealed for another use
            new ProtectedOrderTickets(protection).Issue(company),
            // sealed with the server's own keys, but its two hours are over
            new ProtectedRenewalTickets(protection, Options.Create(new SiteMailOptions()), new Past(DateTimeOffset.UtcNow.AddHours(-3))).Issue(new RenewalTicketData(company, null, null)),
            // of a company that is not there
            new ProtectedRenewalTickets(protection, Options.Create(new SiteMailOptions()), TimeProvider.System).Issue(new RenewalTicketData(Guid.NewGuid(), null, null)),
        ];

        using var site = Client(factory, "https://localhost");
        foreach (var ticket in refused)
        {
            var answer = await Post(site, "/api/site/orders/renewal", new { ticket }, HttpStatusCode.BadRequest);
            Assert.Equal("order.renewal.invalid", answer.GetProperty("code").GetString());
            await Post(site, "/api/site/orders", new
            {
                request = Guid.NewGuid(),
                plan = "Ouro",
                people = 120,
                value = 1472,
                cnpj = "98765432000198",
                company = "Boreal",
                key = "boreal",
                name = "Ana Lima",
                email = "ana@boreal.test",
                phone = "(11) 98888-7777",
                method = "pix",
                renewalTicket = ticket,
            }, HttpStatusCode.BadRequest);
        }

        await using (var scope = factory.Services.CreateAsyncScope())
            Assert.False(await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().SiteOrders.AnyAsync());
        Assert.Empty(asaas.Payments);
    }

    /// <summary>A clock stopped in the past, to seal a ticket whose time is over.</summary>
    private sealed class Past(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static WebApplicationFactory<Program> WithAsaas(SipatOnlineApiFactory source, AsaasStub asaas) => source.WithWebHostBuilder(builder =>
    {
        builder.UseSetting("SipatOnline:PaymentVault:Key", Convert.ToBase64String(new byte[32]));
        builder.ConfigureServices(services => services.AddHttpClient(nameof(AsaasClient)).ConfigurePrimaryHttpMessageHandler(() => asaas));
    });

    private static HttpClient Client(WebApplicationFactory<Program> factory, string address) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(address), AllowAutoRedirect = false });

    private static async Task<HttpClient> SignInAsync(WebApplicationFactory<Program> factory)
    {
        var admin = Client(factory, "https://integration-test.localhost");
        await TrainingAudienceScenario.SendAs(admin, HttpMethod.Post, "/api/identity/login", new LoginRequest("admin-root", "AdminPassword123"), HttpStatusCode.NoContent);
        return admin;
    }

    private static async Task<JsonElement> Post(HttpClient client, string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await client.PostAsJsonAsync(path, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{path}: {(int)response.StatusCode} {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
    }

    private static async Task<HttpStatusCode> Notice(HttpClient client, string charge)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/site/payments/asaas")
        {
            Content = JsonContent.Create(new { id = "evt_1", @event = "PAYMENT_RECEIVED", payment = new { id = charge, status = "RECEIVED", value = 1472 } }),
        };
        request.Headers.TryAddWithoutValidation("asaas-access-token", Token);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }
}
