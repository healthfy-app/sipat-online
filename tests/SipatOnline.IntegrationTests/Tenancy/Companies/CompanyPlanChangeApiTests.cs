using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.IntegrationTests.Tenancy.Companies;

/// <summary>
/// The plan decides what a company can personalize, and the operator changes it.
/// </summary>
public sealed class CompanyPlanChangeApiTests : CompanyPlanScene
{
    [DockerFact]
    public async Task Plan_DecidesWhatACompanyCanPersonalize_AndTheOperatorChangesIt()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        Guid readyVideo, freeVideo;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            readyVideo = await AddVideoAsync(db, "A1V1 - Ergonomia");
            freeVideo = await AddVideoAsync(db, "A9V1 - Fora das grades");
            await AddThemeAsync(db, "Ergonomia", "Opção 1 · 1 aulas\nGrade pronta.", readyVideo);
            await AddThemeAsync(db, "Tema avulso", "Sem grade.", freeVideo);
        }

        using var operatorClient = Client(factory, "ops.localhost");
        await Send(operatorClient, HttpMethod.Post, "/api/platform/identity/login", new LoginRequest("platform-operator", "PlatformPassword123"), HttpStatusCode.NoContent);

        // a company is created with a plan
        await Send(operatorClient, HttpMethod.Post, "/api/platform/companies",
            new CreateTenantRequest("acme-plano", "Acme Plano", "acme-admin", "Admin Acme", "AdminPassword123", "Bronze"), HttpStatusCode.Created);
        await Send(operatorClient, HttpMethod.Post, "/api/platform/companies",
            new CreateTenantRequest("acme-ruim", "Acme Ruim", "ruim-admin", "Admin", "AdminPassword123", "Platina"), HttpStatusCode.BadRequest);
        var dashboard = await Get(operatorClient, "/api/platform/dashboard");
        var acme = Assert.Single(dashboard.EnumerateArray(), item => item.GetProperty("key").GetString() == "acme-plano");
        Assert.Equal("Bronze", acme.GetProperty("plan").GetString());
        var companyId = acme.GetProperty("id").GetGuid();

        using var admin = Client(factory, "acme-plano.localhost");
        await Send(admin, HttpMethod.Post, "/api/identity/login", new LoginRequest("acme-admin", "AdminPassword123"), HttpStatusCode.NoContent);

        // Bronze: every assunto is available, no quiz and no own identity; the company is told its plan
        var capabilities = await Get(admin, "/api/admin/capabilities");
        Assert.False(capabilities.GetProperty("customizeGrid").GetBoolean());
        Assert.False(capabilities.GetProperty("customBranding").GetBoolean());
        Assert.False(capabilities.GetProperty("quizzes").GetBoolean());
        Assert.Equal("Bronze", capabilities.GetProperty("plan").GetString());

        var catalog = await Get(admin, "/api/admin/sipat-catalog");
        Assert.Equal(["Ergonomia", "Tema avulso"], catalog.GetProperty("courses").EnumerateArray().Select(item => item.GetProperty("title").GetString()).Order());
        Assert.Equal(2, catalog.GetProperty("videos").GetArrayLength());

        // Bronze does not build its own: it takes one of the operation's ready, whole, and it is published at once
        var start = new DateTimeOffset(2026, 11, 9, 0, 0, 0, TimeSpan.Zero);
        var training = new { title = "SIPAT 2026", description = (string?)null, startsAt = start, endsAt = start.AddDays(1) };
        var refused = await Send(admin, HttpMethod.Post, "/api/admin/sipats", training, HttpStatusCode.Forbidden);
        Assert.Equal("sipat.plan_required", refused.GetProperty("code").GetString());
        Assert.Equal("Prata", refused.GetProperty("plan").GetString());
        var readyId = catalog.GetProperty("courses").EnumerateArray().Single(item => item.GetProperty("title").GetString() == "Ergonomia").GetProperty("id").GetGuid();
        var sipatId = (await Send(admin, HttpMethod.Post, "/api/admin/sipats/from-ready",
            new { courseId = readyId, startsOn = "2026-11-09" }, HttpStatusCode.Created)).GetProperty("id").GetGuid();
        Assert.Single((await Get(admin, $"/api/admin/sipats/{sipatId}/plan")).EnumerateArray());
        Assert.Equal("Published", (await Get(admin, $"/api/admin/sipats/{sipatId}")).GetProperty("status").GetString());
        using var operatorIn = await OperatorInAsync(factory, companyId);

        // the operator takes the loose assunto out of Bronze: the company stops seeing it and cannot save a day with it
        var matrix = await Get(operatorClient, "/api/platform/catalog/plan-subjects");
        Assert.Equal(2, matrix.GetProperty("courses").GetArrayLength());
        Assert.Empty(matrix.GetProperty("excluded").GetProperty("Bronze").EnumerateArray());
        var looseId = matrix.GetProperty("courses").EnumerateArray().Single(item => item.GetProperty("title").GetString() == "Tema avulso").GetProperty("id").GetGuid();
        using (var removed = await Raw(operatorClient, HttpMethod.Put, "/api/platform/catalog/plan-subjects/Bronze", new { excludedCourseIds = new[] { looseId } }))
            Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(["Ergonomia"], (await Get(admin, "/api/admin/sipat-catalog")).GetProperty("courses").EnumerateArray().Select(item => item.GetProperty("title").GetString()));
        await Send(admin, HttpMethod.Put, $"/api/admin/sipats/{sipatId}/plan", new { days = new[] { Day("Grade minha", readyVideo) } }, HttpStatusCode.Forbidden);
        await Send(operatorIn, HttpMethod.Put, $"/api/admin/sipats/{sipatId}/plan", new { days = new[] { Day("Assunto fora do plano", freeVideo) } }, HttpStatusCode.BadRequest);
        await Send(admin, HttpMethod.Post, "/api/admin/sipats/from-ready", new { courseId = looseId, startsOn = "2026-11-09" }, HttpStatusCode.BadRequest);
        // other plans keep it
        Assert.Single((await Get(operatorClient, "/api/platform/catalog/plan-subjects")).GetProperty("excluded").GetProperty("Bronze").EnumerateArray());
        using (var back = await Raw(operatorClient, HttpMethod.Put, "/api/platform/catalog/plan-subjects/Bronze", new { excludedCourseIds = Array.Empty<Guid>() }))
            Assert.Equal(HttpStatusCode.NoContent, back.StatusCode);
        Assert.Equal(2, (await Get(admin, "/api/admin/sipat-catalog")).GetProperty("courses").GetArrayLength());

        // categories: the library starts without any, the operator adds, renames and places a subject in one; deleting it only unplaces the subject
        Assert.Empty((await Get(operatorClient, "/api/platform/catalog/categories")).EnumerateArray());
        await Send(operatorClient, HttpMethod.Post, "/api/platform/catalog/categories", new { name = "Postura" }, HttpStatusCode.Created);
        var created = await Send(operatorClient, HttpMethod.Post, "/api/platform/catalog/categories", new { name = "  Ergonomia  " }, HttpStatusCode.Created);
        var categoryId = created.GetProperty("id").GetGuid();
        Assert.Equal("Ergonomia", created.GetProperty("name").GetString());
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/catalog/categories/{categoryId}", new { name = "Postura" }, HttpStatusCode.BadRequest);
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/catalog/categories/{categoryId}", new { name = "Ergonomia e movimento" }, HttpStatusCode.NoContent);
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/catalog/courses/{looseId}/category", new { categoryId }, HttpStatusCode.NoContent);
        Assert.Equal(1, (await Get(operatorClient, "/api/platform/catalog/categories")).EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == categoryId).GetProperty("courseCount").GetInt32());
        Assert.Equal(categoryId, (await Get(operatorClient, "/api/platform/catalog/plan-subjects")).GetProperty("courses").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == looseId).GetProperty("categoryId").GetGuid());
        await Send(operatorClient, HttpMethod.Delete, $"/api/platform/catalog/categories/{categoryId}", new { }, HttpStatusCode.NoContent);
        Assert.Equal(JsonValueKind.Null, (await Get(operatorClient, "/api/platform/catalog/plan-subjects")).GetProperty("courses").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == looseId).GetProperty("categoryId").ValueKind);
        using (var intruder = await Raw(admin, HttpMethod.Post, "/api/platform/catalog/categories", new { name = "Intrusa" }))
            Assert.NotEqual(HttpStatusCode.Created, intruder.StatusCode);
        // a company cannot change what a plan offers
        using (var denied = await Raw(admin, HttpMethod.Put, "/api/platform/catalog/plan-subjects/Bronze", new { excludedCourseIds = new[] { looseId } }))
            Assert.NotEqual(HttpStatusCode.NoContent, denied.StatusCode);
        await Send(admin, HttpMethod.Put, "/api/tenant/branding/appearance", new { primaryColor = "#123456", secondaryColor = "#FFFFFF" }, HttpStatusCode.Forbidden);

        // the operator moves the company to Prata: the whole catalog and personalized grids, still no own identity
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/companies/{companyId}/plan", new { plan = "Prata" });
        Assert.True((await Get(admin, "/api/admin/capabilities")).GetProperty("customizeGrid").GetBoolean());
        await Send(admin, HttpMethod.Put, $"/api/admin/sipats/{sipatId}/plan", new { days = new[] { Day("Tema avulso", freeVideo) } });
        await Send(admin, HttpMethod.Put, "/api/tenant/branding/appearance", new { primaryColor = "#123456", secondaryColor = "#FFFFFF" }, HttpStatusCode.Forbidden);

        // Ouro: own logo and colors
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/companies/{companyId}/plan", new { plan = "Ouro" });
        Assert.True((await Get(admin, "/api/admin/capabilities")).GetProperty("customBranding").GetBoolean());
        using var branding = await Raw(admin, HttpMethod.Put, "/api/tenant/branding/appearance", new { primaryColor = "#123456", secondaryColor = "#FFFFFF" });
        Assert.NotEqual(HttpStatusCode.Forbidden, branding.StatusCode);

        await Send(operatorClient, HttpMethod.Put, $"/api/platform/companies/{companyId}/plan", new { plan = "Platina" }, HttpStatusCode.BadRequest);

        // the administrator corrects a collaborator: registration and password, only for participants
        var ana = await Send(admin, HttpMethod.Post, "/api/admin/users", new { loginIdentifier = "ana.lima", displayName = "Ana Lima", initialPassword = "SenhaInicial123", role = "Participant" }, HttpStatusCode.Created);
        var anaId = ana.GetProperty("id").GetGuid();
        var other = await Send(admin, HttpMethod.Post, "/api/admin/users", new { loginIdentifier = "bia.souza", displayName = "Bia Souza", initialPassword = "SenhaInicial123", role = "Participant" }, HttpStatusCode.Created);
        var changed = await Send(admin, HttpMethod.Put, $"/api/admin/users/{anaId}/login", new { loginIdentifier = "ana.lima.2" });
        Assert.Equal("ana.lima.2", changed.GetProperty("loginIdentifier").GetString());
        var taken = await Send(admin, HttpMethod.Put, $"/api/admin/users/{anaId}/login", new { loginIdentifier = "bia.souza" }, HttpStatusCode.Conflict);
        Assert.Equal("identity.login_identifier.duplicate", taken.GetProperty("code").GetString());
        await Send(admin, HttpMethod.Put, $"/api/admin/users/{anaId}/password", new { newPassword = "NovaSenha456" }, HttpStatusCode.NoContent);
        await Send(admin, HttpMethod.Put, $"/api/admin/users/{anaId}/password", new { newPassword = "" }, HttpStatusCode.BadRequest);
        using (var signIn = Client(factory, "acme-plano.localhost"))
        {
            await Send(signIn, HttpMethod.Post, "/api/identity/login", new LoginRequest("ana.lima", "NovaSenha456"), HttpStatusCode.Unauthorized);
            await Send(signIn, HttpMethod.Post, "/api/identity/login", new LoginRequest("ana.lima.2", "NovaSenha456"), HttpStatusCode.NoContent);
        }
        // administrators do not change one another here, nor themselves
        var adminId = (await Get(admin, "/api/identity/session")).GetProperty("id").GetGuid();
        await Send(admin, HttpMethod.Put, $"/api/admin/users/{adminId}/password", new { newPassword = "OutraSenha789" }, HttpStatusCode.Conflict);
        // the operation does, from its own pages
        operatorClient.DefaultRequestHeaders.Add("X-Sipat-Company", companyId.ToString());
        await Send(operatorClient, HttpMethod.Put, $"/api/admin/users/{adminId}/password", new { newPassword = "OutraSenha789" }, HttpStatusCode.NoContent);
        operatorClient.DefaultRequestHeaders.Remove("X-Sipat-Company");
        // its list of people is of the unit asked
        Assert.Equal(0, (await Get(operatorClient, $"/api/platform/companies/{companyId}/employees?unitId={Guid.NewGuid()}")).GetProperty("totalCount").GetInt32());

        // the administrator cannot change the plan
        await Send(admin, HttpMethod.Put, $"/api/platform/companies/{companyId}/plan", new { plan = "Diamante" }, HttpStatusCode.NotFound);
    }
}
