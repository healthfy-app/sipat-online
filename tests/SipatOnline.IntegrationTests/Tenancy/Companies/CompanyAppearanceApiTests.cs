using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Api.Middleware;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Endpoints.Appearance;

namespace SipatOnline.IntegrationTests.Tenancy.Companies;

/// <summary>
/// The banner, colors and appearance of each company, kept apart from the others and from the neutral base host.
/// </summary>
public sealed class CompanyAppearanceApiTests : CompanyAccessScene
{
    [DockerFact]
    public async Task PortalBanner_IsStoredServedAndRemovedPerCompany_AndColorsAreNotContrastChecked()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString, true);
        await InitializeAsync(factory);
        using var root = Client(factory, "localhost");
        await LoginAsync(root, "platform-operator", "PlatformPassword123", true);
        await CreateCompanyAsync(root, "banner-company");
        using var admin = Client(factory, "banner-company.localhost");
        using var other = Client(factory, "integration-test.localhost");
        await LoginAsync(admin, "client-admin", "CompanyAdminPassword123");
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGP4z8AAAAMBAQDJ/pLvAAAAAElFTkSuQmCC");
        var path = "/api/tenant/branding/appearance";

        // sem regra de contraste: cores parecidas são aceitas
        TenantBrandingResponse saved;
        using (var response = await MutateAsync(admin, HttpMethod.Put, path,
            new TenantAppearanceRequest("#777777", "#FFFFFF", null, false, Convert.ToBase64String(png))))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            saved = (await response.Content.ReadFromJsonAsync<TenantBrandingResponse>())!;
            Assert.Equal("#777777", saved.PrimaryColor);
            Assert.Matches(@"^/api/tenant/banner/banner-company\?v=[0-9a-f]+$", saved.BannerReference);
        }

        using var anonymous = Client(factory, "banner-company.localhost");
        Assert.Equal(saved, await anonymous.GetFromJsonAsync<TenantBrandingResponse>("/api/tenant/branding"));
        using (var image = await anonymous.GetAsync(saved.BannerReference))
        {
            Assert.Equal(HttpStatusCode.OK, image.StatusCode);
            Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
            Assert.Equal(png, await image.Content.ReadAsByteArrayAsync());
        }
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(saved.BannerReference)).StatusCode);

        foreach (var (banner, status) in new[]
        {
            (Convert.ToBase64String(new byte[] { 1, 2, 3 }), HttpStatusCode.BadRequest),
            (Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("isto não é uma imagem, é só texto comprido")), HttpStatusCode.BadRequest),
            (Convert.ToBase64String(new byte[1_500_001]), HttpStatusCode.RequestEntityTooLarge),
        })
        {
            using var invalid = await MutateAsync(admin, HttpMethod.Put, path,
                new TenantAppearanceRequest("#777777", "#FFFFFF", null, false, banner));
            Assert.Equal(status, invalid.StatusCode);
        }
        using (var both = await MutateAsync(admin, HttpMethod.Put, path,
            new TenantAppearanceRequest("#777777", "#FFFFFF", null, false, Convert.ToBase64String(png), true)))
            Assert.Equal(HttpStatusCode.BadRequest, both.StatusCode);

        using (var removed = await MutateAsync(admin, HttpMethod.Put, path,
            new TenantAppearanceRequest("#777777", "#FFFFFF", null, false, null, true)))
        {
            Assert.Equal(HttpStatusCode.OK, removed.StatusCode);
            Assert.Null((await removed.Content.ReadFromJsonAsync<TenantBrandingResponse>())!.BannerReference);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(saved.BannerReference)).StatusCode);
    }

    [DockerFact]
    public async Task BaseHost_IsNeutralAndAppearancePersistsWithTenantIsolation()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString, true);
        await InitializeAsync(factory);
        using var root = Client(factory, "localhost");
        using var tenant = Client(factory, "integration-test.localhost");
        var neutral = await root.GetFromJsonAsync<TenantBrandingResponse>("/api/tenant/branding");
        Assert.NotNull(neutral);
        Assert.Equal("platform", neutral.TenantKey);
        Assert.Equal("SIPAT Online", neutral.TenantName);
        Assert.Null(neutral.LogoReference);
        Assert.Equal("integration-test", (await tenant.GetFromJsonAsync<TenantBrandingResponse>("/api/tenant/branding"))!.TenantKey);

        await LoginAsync(root, "platform-operator", "PlatformPassword123", true);
        var actor = (await root.GetFromJsonAsync<JsonElement>("/api/platform/identity/session")).GetProperty("id").GetGuid().ToString();
        var company = await CreateCompanyAsync(root, "appearance-company");
        using var admin = Client(factory, "appearance-company.localhost");
        await LoginAsync(admin, "client-admin", "CompanyAdminPassword123");
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGP4z8AAAAMBAQDJ/pLvAAAAAElFTkSuQmCC");
        byte[]? certificateLogo;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var entity = await db.Tenants.SingleAsync(item => item.Id == company.Id);
            entity.CertificateLogoData = png;
            entity.CertificateLogoContentType = "image/png";
            await db.SaveChangesAsync();
            certificateLogo = entity.CertificateLogoData;
        }
        var path = "/api/tenant/branding/appearance";
        using (var missingCsrf = await admin.PutAsJsonAsync(path, new TenantAppearanceRequest("#123456", "#FFFFFF")))
            Assert.Equal(HttpStatusCode.BadRequest, missingCsrf.StatusCode);
        TenantBrandingResponse saved;
        using (var response = await MutateAsync(admin, HttpMethod.Put, path,
            new TenantAppearanceRequest("#123456", "#FFFFFF", Convert.ToBase64String(png))))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            saved = (await response.Content.ReadFromJsonAsync<TenantBrandingResponse>())!;
            Assert.Equal("#123456", saved.PrimaryColor);
            Assert.Equal("#FFFFFF", saved.SecondaryColor);
            Assert.Matches(@"^/api/tenant/logo/appearance-company\?v=[a-f0-9]{16}$", saved.LogoReference);
        }
        using var anonymous = Client(factory, "appearance-company.localhost");
        Assert.Equal(saved, await anonymous.GetFromJsonAsync<TenantBrandingResponse>("/api/tenant/branding"));
        using (var image = await anonymous.GetAsync(saved.LogoReference))
        {
            Assert.Equal(HttpStatusCode.OK, image.StatusCode);
            Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
            Assert.Equal(png, await image.Content.ReadAsByteArrayAsync());
        }
        Assert.Equal(HttpStatusCode.NotFound, (await tenant.GetAsync(saved.LogoReference)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await root.GetAsync(saved.LogoReference)).StatusCode);

        foreach (var (request, status) in new[]
        {
            (new TenantAppearanceRequest("invalid", "#FFFFFF"), HttpStatusCode.BadRequest),
            (new TenantAppearanceRequest("#123456", "#FFFFFF", "not-base64"), HttpStatusCode.BadRequest),
            (new TenantAppearanceRequest("#123456", "#FFFFFF", "AA=="), HttpStatusCode.BadRequest),
            (new TenantAppearanceRequest("#123456", "#FFFFFF", Convert.ToBase64String(new byte[262145])), HttpStatusCode.RequestEntityTooLarge),
            (new TenantAppearanceRequest("#123456", "#FFFFFF", Convert.ToBase64String(png), true), HttpStatusCode.BadRequest)
        })
        {
            using var invalid = await MutateAsync(admin, HttpMethod.Put, path, request);
            Assert.Equal(status, invalid.StatusCode);
            Assert.Equal(saved, await anonymous.GetFromJsonAsync<TenantBrandingResponse>("/api/tenant/branding"));
        }

        root.DefaultRequestHeaders.Add(PlatformCompanyContextMiddleware.HeaderName, company.Id.ToString());
        using (var ownerSave = await MutateAsync(root, HttpMethod.Put, path, new TenantAppearanceRequest("#767676", "#FFFFFF")))
            Assert.Equal(HttpStatusCode.OK, ownerSave.StatusCode);
        root.DefaultRequestHeaders.Remove(PlatformCompanyContextMiddleware.HeaderName);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var entity = await db.Tenants.AsNoTracking().SingleAsync(item => item.Id == company.Id);
            Assert.Equal("#767676", entity.PrimaryColor);
            Assert.Equal(png, entity.PortalLogoData);
            Assert.Equal(certificateLogo, entity.CertificateLogoData);
            var audit = await db.AuditEntries.AsNoTracking().Where(item =>
                item.TenantId == company.Id && item.Action == "tenant.appearance.updated").ToListAsync();
            Assert.Equal(2, audit.Count);
            Assert.Single(audit, item => item.ActorId == actor);
        }
        using (var removed = await MutateAsync(admin, HttpMethod.Put, path, new TenantAppearanceRequest("#123456", "#FFFFFF", RemoveLogo: true)))
        {
            Assert.Equal(HttpStatusCode.OK, removed.StatusCode);
            Assert.Null((await removed.Content.ReadFromJsonAsync<TenantBrandingResponse>())!.LogoReference);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(saved.LogoReference)).StatusCode);
        Assert.Equal("platform", (await root.GetFromJsonAsync<TenantBrandingResponse>("/api/tenant/branding"))!.TenantKey);
    }
}
