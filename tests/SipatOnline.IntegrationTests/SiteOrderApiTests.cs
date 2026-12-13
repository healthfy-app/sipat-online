using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Infrastructure.Orders;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

/// <summary>The purchase on the site, through the API and the database, with PicPay in memory: from the order to the first sign-in.</summary>
public sealed class SiteOrderApiTests
{
    private const string Token = "um-token-de-aviso";

    [DockerFact]
    public async Task A_paid_order_opens_the_company_and_the_buyer_signs_in()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        using var picpay = new PicPayStub();
        await using var source = new SipatOnlineApiFactory(postgres.GetConnectionString());
        await using var factory = WithPicPay(source, picpay);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<IPaymentAccountStore>()
                .SaveAsync(new PaymentAccount(PicPayStub.ClientId, PicPayStub.ClientSecret, Token, true, DateTimeOffset.UtcNow), CancellationToken.None);
            // the database keeps the account, and nothing in it can be read there
            var seal = (await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().PaymentAccounts.SingleAsync()).Seal;
            Assert.DoesNotContain(PicPayStub.ClientSecret, seal + System.Text.Encoding.Latin1.GetString(Convert.FromBase64String(seal)), StringComparison.Ordinal);
        }

        using var site = Client(factory, "https://localhost");

        var state = await site.GetFromJsonAsync<JsonElement>("/api/site/payments");
        Assert.Equal((true, true), (state.GetProperty("on").GetBoolean(), state.GetProperty("test").GetBoolean()));

        var purchase = new
        {
            request = Guid.NewGuid(),
            plan = "Ouro",
            people = 120,
            value = 981,
            cnpj = "98765432000198",
            company = "Boa Safra",
            key = "boa-safra",
            name = "Ana Lima",
            email = "ana@boasafra.com.br",
            phone = "(11) 98888-7777",
            method = "pix",
        };
        var order = await Post(site, "/api/site/orders", purchase);
        var ticket = order.GetProperty("ticket").GetString();
        var charge = Assert.Single(picpay.Charges.Keys);
        Assert.Equal(("Pending", $"00020126-{charge}"), (order.GetProperty("status").GetString(), order.GetProperty("pixCode").GetString()));
        // the same request is the same order; its ticket is sealed anew each time, and any of them opens it
        Assert.Equal(order.GetProperty("number").GetString(), (await Post(site, "/api/site/orders", purchase)).GetProperty("number").GetString());
        Assert.Single(picpay.Charges);
        await Post(site, "/api/site/orders/activate", new { ticket, password = "senha-da-ana" }, HttpStatusCode.Conflict);

        // the notice says "paid", but only the secret and PicPay's own answer count
        Assert.Equal(HttpStatusCode.Unauthorized, await Notice(site, charge, "outro-token"));
        Assert.Equal(HttpStatusCode.OK, await Notice(site, charge, $"Bearer {Token}"));
        Assert.Equal("Pending", await Status(site, ticket));

        picpay.Charges[charge]["chargeStatus"] = "PAID";
        picpay.Failure = HttpStatusCode.InternalServerError;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, await Notice(site, charge, Token));
        picpay.Failure = null;
        Assert.Equal(HttpStatusCode.OK, await Notice(site, charge, Token));
        Assert.Equal(HttpStatusCode.OK, await Notice(site, charge, Token));
        Assert.Equal("Paid", await Status(site, ticket));

        // the charge and the notices left their signs on the account
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var pulse = await scope.ServiceProvider.GetRequiredService<IPaymentPulse>().ReadAsync(CancellationToken.None);
            Assert.True(pulse is { NoticeAt: not null, ChargedAt: not null, IsFailing: false });
        }

        // a password the platform refuses gives the order back as it was
        await Post(site, "/api/site/orders/activate", new { ticket, password = "1" }, HttpStatusCode.BadRequest);
        Assert.Equal("Paid", await Status(site, ticket));

        Assert.Equal("Active", (await Post(site, "/api/site/orders/activate", new { ticket, password = "senha-da-ana" })).GetProperty("status").GetString());
        await Post(site, "/api/site/orders/activate", new { ticket, password = "senha-da-ana" }, HttpStatusCode.Conflict);
        await Post(site, "/api/site/orders/status", new { ticket = ticket + "x", check = false }, HttpStatusCode.NotFound);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var company = await db.Tenants.SingleAsync(tenant => tenant.Key == "boa-safra");
            Assert.Equal(((int)CompanyPlan.Ouro, (int?)150, true), ((int)company.Plan, company.MaxPeople, company.IsActive));
            var kept = await db.SiteOrders.SingleAsync();
            Assert.Equal((Guid?)company.Id, kept.OpenedCompanyId);
            // three notices of one payment and one portal created: the buyer's e-mail, the operation's and the welcome, one of each
            Assert.Equal(new[] { 0, 1, 2 }, await db.SiteMails.OrderBy(mail => mail.Kind).Select(mail => mail.Kind).ToArrayAsync());
        }

        using var portal = Client(factory, "https://boa-safra.localhost");
        var antiforgery = await portal.GetFromJsonAsync<JsonElement>("/api/identity/antiforgery");
        using var login = new HttpRequestMessage(HttpMethod.Post, "/api/identity/login") { Content = JsonContent.Create(new LoginRequest("ana@boasafra.com.br", "senha-da-ana")) };
        login.Headers.Add("X-CSRF-TOKEN", antiforgery.GetProperty("requestToken").GetString());
        using var signedIn = await portal.SendAsync(login);
        Assert.Equal(HttpStatusCode.NoContent, signedIn.StatusCode);
    }

    [DockerFact]
    public async Task A_card_typed_on_the_site_pays_the_order_once_and_one_the_bank_denies_leaves_it_to_be_paid()
    {
        const string approved = "card_t/AIChh82EgN440hTW8vQq";
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        using var picpay = new PicPayStub();
        await using var source = new SipatOnlineApiFactory(postgres.GetConnectionString());
        await using var factory = WithPicPay(source, picpay);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
            var accounts = scope.ServiceProvider.GetRequiredService<IPaymentAccountStore>();
            await accounts.SaveAsync(new PaymentAccount(PicPayStub.ClientId, PicPayStub.ClientSecret, Token, true, DateTimeOffset.UtcNow), CancellationToken.None);
            await accounts.SetCardAsync(new CardTerms("98765432000198", "tok-do-checkout", 3), CancellationToken.None);
        }

        using var site = Client(factory, "https://localhost");

        // the site learns the terms of the card, which are no secret, and nothing else of the account
        var state = await site.GetFromJsonAsync<JsonElement>("/api/site/payments");
        Assert.Equal(new[] { "boleto", "card", "on", "pix", "test" }, state.EnumerateObject().Select(property => property.Name).Order());
        var terms = state.GetProperty("card");
        Assert.Equal(("98765432000198", "tok-do-checkout", 3),
            (terms.GetProperty("merchant").GetString(), terms.GetProperty("token").GetString(), terms.GetProperty("installments").GetInt32()));

        var order = await Post(site, "/api/site/orders", new
        {
            request = Guid.NewGuid(),
            plan = "Ouro",
            people = 120,
            value = 981,
            cnpj = "98765432000198",
            company = "Boa Safra",
            key = "boa-safra",
            name = "Ana Lima",
            email = "ana@boasafra.com.br",
            phone = "(11) 98888-7777",
            method = "card",
        });
        var ticket = order.GetProperty("ticket").GetString();
        Assert.Equal(("Pending", "Card", false), (order.GetProperty("status").GetString(), order.GetProperty("method").GetString(), order.GetProperty("confirming").GetBoolean()));
        // nothing is charged until the card comes
        Assert.Empty(picpay.Charges);

        await Post(site, "/api/site/orders/card", new { ticket, token = approved, installments = 4 }, HttpStatusCode.BadRequest);
        await Post(site, "/api/site/orders/card", new { ticket = ticket + "x", token = approved, installments = 1 }, HttpStatusCode.NotFound);
        Assert.Empty(picpay.Charges);

        // the bank denies the first card: the order goes on waiting, and may be paid at once
        await Post(site, "/api/site/orders/card", new { ticket, token = PicPayStub.DeniedToken, installments = 1 }, HttpStatusCode.UnprocessableEntity);
        Assert.Equal("Pending", await Status(site, ticket));

        var paid = await Post(site, "/api/site/orders/card", new { ticket, token = approved, installments = 3 });
        Assert.Equal(("Paid", false), (paid.GetProperty("status").GetString(), paid.GetProperty("confirming").GetBoolean()));
        // a click that comes after finds the order paid and sends no card
        Assert.Equal("Paid", (await Post(site, "/api/site/orders/card", new { ticket, token = approved, installments = 3 })).GetProperty("status").GetString());
        Assert.Equal(2, picpay.Charges.Count);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var kept = await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().SiteOrders.SingleAsync();
            Assert.Equal((2, $"{kept.Id:N}-2", (string?)null), (kept.CardAttempts, kept.ChargeId, kept.PixCode));
            var pulse = await scope.ServiceProvider.GetRequiredService<IPaymentPulse>().ReadAsync(CancellationToken.None);
            Assert.True(pulse is { ChargedAt: not null, IsFailing: false });
        }

        Assert.Equal("Active", (await Post(site, "/api/site/orders/activate", new { ticket, password = "senha-da-ana" })).GetProperty("status").GetString());
    }

    private static WebApplicationFactory<Program> WithPicPay(SipatOnlineApiFactory source, PicPayStub picpay) => source.WithWebHostBuilder(builder =>
    {
        builder.UseSetting("SipatOnline:PaymentVault:Key", Convert.ToBase64String(new byte[32]));
        builder.ConfigureServices(services => services.AddHttpClient(nameof(PicPayClient)).ConfigurePrimaryHttpMessageHandler(() => picpay));
    });

    private static HttpClient Client(WebApplicationFactory<Program> factory, string address) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(address), AllowAutoRedirect = false });

    private static async Task<string?> Status(HttpClient client, string? ticket) =>
        (await Post(client, "/api/site/orders/status", new { ticket, check = false })).GetProperty("status").GetString();

    private static async Task<JsonElement> Post(HttpClient client, string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await client.PostAsJsonAsync(path, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{path}: {(int)response.StatusCode} {text}");
        return JsonDocument.Parse(text).RootElement;
    }

    private static async Task<HttpStatusCode> Notice(HttpClient client, string charge, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/site/payments/picpay")
        {
            Content = JsonContent.Create(new { type = "TransactionUpdateMessage", id = "evt_1", data = new { status = "PAID", amount = 98_100, merchantChargeId = charge } }),
        };
        request.Headers.TryAddWithoutValidation("Authorization", token);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }
}
