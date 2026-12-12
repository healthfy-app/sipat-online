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
using SipatOnline.Tenancy.Application.Orders;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

/// <summary>The purchase on the site, through the API and the database, with Asaas in memory: from the order to the first sign-in.</summary>
public sealed class SiteOrderApiTests
{
    private const string Token = "um-token-de-aviso-com-mais-de-32-caracteres";

    [DockerFact]
    public async Task A_paid_order_opens_the_company_and_the_buyer_signs_in()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        using var asaas = new AsaasStub();
        await using var source = new SipatOnlineApiFactory(postgres.GetConnectionString());
        await using var factory = source.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SipatOnline:Asaas:ApiKey", AsaasStub.Key);
            builder.UseSetting("SipatOnline:Asaas:WebhookToken", Token);
            builder.ConfigureServices(services => services.AddHttpClient(nameof(IPaymentGateway)).ConfigurePrimaryHttpMessageHandler(() => asaas));
        });
        await using (var scope = factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
        using var site = Client(factory, "https://localhost");

        var state = await site.GetFromJsonAsync<JsonElement>("/api/site/payments");
        Assert.Equal((true, true), (state.GetProperty("on").GetBoolean(), state.GetProperty("test").GetBoolean()));

        var order = await Post(site, "/api/site/orders", new
        {
            plan = "Ouro",
            people = 120,
            value = 981,
            cnpj = "11222333000181",
            company = "Boa Safra",
            key = "boa-safra",
            name = "Ana Lima",
            email = "ana@boasafra.com.br",
            phone = "(11) 98888-7777",
            method = "pix",
        });
        var ticket = order.GetProperty("ticket").GetString();
        Assert.Equal(("Pending", "00020126-pay_1"), (order.GetProperty("status").GetString(), order.GetProperty("pixCode").GetString()));
        await Post(site, "/api/site/orders/activate", new { ticket, password = "senha-da-ana" }, HttpStatusCode.Conflict);

        // the notice says "paid", but only the secret and Asaas's own answer count
        Assert.Equal(HttpStatusCode.Unauthorized, await Notice(site, "outro-token"));
        Assert.Equal(HttpStatusCode.OK, await Notice(site, Token));
        Assert.Equal("Pending", await Status(site, ticket));

        asaas.Payments["pay_1"]["status"] = "RECEIVED";
        asaas.Failure = HttpStatusCode.InternalServerError;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, await Notice(site, Token));
        asaas.Failure = null;
        Assert.Equal(HttpStatusCode.OK, await Notice(site, Token));
        Assert.Equal(HttpStatusCode.OK, await Notice(site, Token));
        Assert.Equal("Paid", await Status(site, ticket));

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

    private static async Task<HttpStatusCode> Notice(HttpClient client, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/site/payments/asaas")
        {
            Content = JsonContent.Create(new { id = "evt_1", @event = "PAYMENT_RECEIVED", payment = new { id = "pay_1", status = "RECEIVED", value = 981 } }),
        };
        request.Headers.Add("asaas-access-token", token);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }
}
