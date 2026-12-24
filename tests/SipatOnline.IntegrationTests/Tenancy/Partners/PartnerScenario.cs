using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Partners;

/// <summary>
/// Two partners, each with one company, and a company of a direct sale (the default company, with its administrator). Every
/// partner's name has <see cref="PartnerMark"/> in it: an operation's list of companies shows it nowhere.
/// </summary>
internal sealed class PartnerScenario : IAsyncDisposable
{
    public const string PartnerMark = "Zparceiro";

    private PartnerScenario(TrainingAudienceScenario direct) => Direct = direct;

    /// <summary>The company of a direct sale, with its administrator signed in.</summary>
    public TrainingAudienceScenario Direct { get; }

    public TrainingAudienceScenario CompanyOfA { get; private set; } = null!;

    public TrainingAudienceScenario CompanyOfB { get; private set; } = null!;

    public Guid PartnerA { get; private set; }

    public Guid PartnerB { get; private set; }

    public HttpClient Operator { get; private set; } = null!;

    public SipatOnlineApiFactory Factory => Direct.Factory;

    public static async Task<PartnerScenario> StartAsync()
    {
        var scenario = new PartnerScenario(await TrainingAudienceScenario.StartAsync());
        scenario.Operator = await scenario.Direct.OperationAsync();
        scenario.CompanyOfA = await scenario.Direct.OtherCompanyAsync("empresa-a", "Empresa do A");
        scenario.CompanyOfB = await scenario.Direct.OtherCompanyAsync("empresa-b", "Empresa do B");
        scenario.PartnerA = await scenario.PartnerAsync("parceiro-a", $"{PartnerMark} Alfa", "11222333000181", scenario.CompanyOfA.TenantId);
        scenario.PartnerB = await scenario.PartnerAsync("parceiro-b", $"{PartnerMark} Beta", "11444777000161", scenario.CompanyOfB.TenantId);
        return scenario;
    }

    /// <summary>A partner straight in the database, taking care of that company.</summary>
    public async Task<Guid> PartnerAsync(string key, string name, string cnpj, Guid company)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var partner = new TenantEntity
        {
            Id = Guid.NewGuid(),
            Key = key,
            Name = name,
            Cnpj = cnpj,
            Kind = TenantKinds.Partner,
            PrimaryColor = "#0F766E",
            SecondaryColor = "#F59E0B",
            CreatedAt = DateTimeOffset.UtcNow,
            IsActive = true
        };
        db.Tenants.Add(partner);
        (await db.Tenants.FindAsync(company))!.PartnerId = partner.Id;
        await db.SaveChangesAsync();
        return partner.Id;
    }

    public const string ManagerPassword = "GestorSenha123";

    /// <summary>A manager of the partner straight in the database, signed in at the partner's address.</summary>
    public async Task<HttpClient> ManagerAsync(Guid partner, string partnerKey, string login)
    {
        await using (var scope = Factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PlatformIdentityUser>>();
            var identifier = LoginIdentifier.Create(login).Value;
            var user = new PlatformIdentityUser
            {
                Id = Guid.NewGuid(),
                UserName = $"account-{Guid.NewGuid():N}",
                TenantId = partner,
                EmployeeIdentifier = identifier.Value,
                NormalizedEmployeeIdentifier = identifier.NormalizedValue,
                DisplayName = $"Gestor {login}",
                CreatedAt = DateTimeOffset.UtcNow,
                IsActive = true
            };
            Assert.True((await users.CreateAsync(user, ManagerPassword)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, PlatformRoles.PartnerManager)).Succeeded);
        }

        var client = ClientAt($"{partnerKey}.localhost");
        Assert.Equal(HttpStatusCode.NoContent, await StatusOf(client, HttpMethod.Post, "/api/identity/login", new LoginRequest(login, ManagerPassword)));
        return client;
    }

    /// <summary>The body of a GET, as text, failing on anything but 200.</summary>
    public static async Task<string> TextAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {path}: {response.StatusCode}: {text}");
        return text;
    }

    /// <summary>The status of a request with the antiforgery token, as the page sends it.</summary>
    public static async Task<HttpStatusCode> StatusOf(HttpClient client, HttpMethod method, string path, object? body = null,
        Guid? company = null, Guid? partner = null) => (await AnswerOf(client, method, path, body, company, partner)).Status;

    /// <summary>The same, with what came back.</summary>
    public static async Task<(HttpStatusCode Status, string Text)> AnswerOf(HttpClient client, HttpMethod method, string path, object? body = null,
        Guid? company = null, Guid? partner = null)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (method != HttpMethod.Get) request.Headers.Add("X-CSRF-TOKEN", token);
        if (company is { } companyId) request.Headers.Add("X-Sipat-Company", companyId.ToString("D"));
        if (partner is { } partnerId) request.Headers.Add("X-Sipat-Partner", partnerId.ToString("D"));
        using var response = await client.SendAsync(request);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    public HttpClient ClientAt(string host) =>
        Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri($"https://{host}"), AllowAutoRedirect = false });

    public async ValueTask DisposeAsync()
    {
        Operator.Dispose();
        await CompanyOfA.DisposeAsync();
        await CompanyOfB.DisposeAsync();
        await Direct.DisposeAsync();
    }
}
