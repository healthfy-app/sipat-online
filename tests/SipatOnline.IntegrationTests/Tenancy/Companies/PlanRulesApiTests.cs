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
/// The rules of the plans page, applied to a company of each plan.
/// </summary>
public sealed class PlanRulesApiTests : CompanyPlanScene
{
    /// <summary>The rules of sipatonline.com.br/plans.html, plan by plan.</summary>
    [DockerFact]
    public async Task Plans_ApplyTheRulesOfThePlansPage()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        Guid first, second, other, internalVideo, internalSubject, readySipat, otherModule;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            first = await AddVideoAsync(db, "A1V1 - Postura");
            second = await AddVideoAsync(db, "A1V2 - Pausas");
            other = await AddVideoAsync(db, "A2V1 - Mente");
            internalVideo = await AddVideoAsync(db, "Boas-vindas da Acme");
            readySipat = await AddThemeAsync(db, "Ergonomia", null, first, second);
            otherModule = await AddThemeAsync(db, "Higiene mental", null, other);
            internalSubject = await AddThemeAsync(db, "Vídeos da Acme", null, internalVideo);
        }

        using var operatorClient = Client(factory, "ops.localhost");
        await Send(operatorClient, HttpMethod.Post, "/api/platform/identity/login", new LoginRequest("platform-operator", "PlatformPassword123"), HttpStatusCode.NoContent);
        await Send(operatorClient, HttpMethod.Post, "/api/platform/companies",
            new CreateTenantRequest("acme-regras", "Acme Regras", "regras-admin", "Admin", "AdminPassword123", "Bronze"), HttpStatusCode.Created);
        await Send(operatorClient, HttpMethod.Post, "/api/platform/companies",
            new CreateTenantRequest("outra-regras", "Outra", "outra-admin", "Admin", "AdminPassword123", "Diamante"), HttpStatusCode.Created);
        var dashboard = await Get(operatorClient, "/api/platform/dashboard");
        var companyId = dashboard.EnumerateArray().Single(item => item.GetProperty("key").GetString() == "acme-regras").GetProperty("id").GetGuid();

        // the operator puts the company's internal videos on the platform: an assunto of its own
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/catalog/plan-subjects/courses/{internalSubject}/company", new { companyId }, HttpStatusCode.NoContent);
        Assert.Equal(companyId, (await Get(operatorClient, "/api/platform/catalog/plan-subjects")).GetProperty("courses").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == internalSubject).GetProperty("companyId").GetGuid());

        const string ownLogo = "/api/tenant/logo/acme-regras?v=0123456789abcdef";
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            await db.Tenants.Where(item => item.Id == companyId)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.PrimaryColor, "#123456").SetProperty(item => item.LogoReference, ownLogo));
        }

        // what is drawn with the company's identity (its portal, and the poster and the link of the signup) is its own only where the plan has it
        async Task AssertIdentityAsync(HttpClient portal, bool own)
        {
            foreach (var path in new[] { "/api/tenant/branding", "/api/admin/signup" })
            {
                var drawn = await Get(portal, path);
                Assert.Equal(own, drawn.GetProperty("primaryColor").GetString() == "#123456");
                Assert.Equal(own ? ownLogo : null, drawn.GetProperty("logoReference").GetString());
            }
        }

        using var admin = Client(factory, "acme-regras.localhost");
        await Send(admin, HttpMethod.Post, "/api/identity/login", new LoginRequest("regras-admin", "AdminPassword123"), HttpStatusCode.NoContent);
        var start = new DateTimeOffset(2026, 11, 9, 0, 0, 0, TimeSpan.Zero);
        using var inCompany = await OperatorInAsync(factory, companyId);
        var sipatId = (await Send(inCompany, HttpMethod.Post, "/api/admin/sipats", new { title = "SIPAT 2026", description = (string?)null, startsAt = start, endsAt = start.AddDays(1) },
            HttpStatusCode.Created)).GetProperty("id").GetGuid();
        var plan = $"/api/admin/sipats/{sipatId}/plan";
        // Conteúdo lists the companies' trainings beside the models: whose each is, and where it stands
        var listed = Assert.Single((await Get(operatorClient, "/api/platform/catalog/sipat-weeks")).EnumerateArray(), item => item.GetProperty("sipatEventId").GetGuid() == sipatId);
        Assert.Equal("Acme Regras", listed.GetProperty("companyName").GetString());
        Assert.Equal("Draft", listed.GetProperty("sipatStatus").GetString());
        Assert.Contains((await Get(operatorClient, "/api/platform/catalog/courses")).EnumerateArray(), item =>
            item.GetProperty("id").GetGuid() == listed.GetProperty("courseId").GetGuid() && item.GetProperty("tenantId").GetGuid() == companyId);
        string[] Titles(JsonElement catalog) => catalog.GetProperty("courses").EnumerateArray().Select(item => item.GetProperty("title").GetString()!).Order().ToArray();

        // Bronze: every training is the operation's, which builds it for the company as it wants. No own identity, no internal videos
        Assert.Equal(["Ergonomia", "Higiene mental"], Titles(await Get(admin, "/api/admin/sipat-catalog")));
        await Send(inCompany, HttpMethod.Put, plan, new { days = new[] { Day("Módulo pronto", second, first) } });
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/catalog/courses/{readySipat}/ready-sipat", new { ready = true }, HttpStatusCode.NoContent);
        Assert.True((await Get(admin, "/api/admin/sipat-catalog")).GetProperty("courses").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == readySipat).GetProperty("isReadySipat").GetBoolean());
        await Send(inCompany, HttpMethod.Put, plan, new { days = new[] { Day("SIPAT pronta", second, first) } });
        await Send(inCompany, HttpMethod.Put, plan, new { days = new[] { Day("Misturado", first, other) } });
        await Send(inCompany, HttpMethod.Put, plan, new { days = new[] { Day("Parte do módulo", first) } });
        await Send(inCompany, HttpMethod.Put, plan, new { days = new[] { Day("Interno", internalVideo) } }, HttpStatusCode.BadRequest);
        // the company sees it, and everything that changes it (or where it stands) is refused, with the plan that has it
        Assert.Single((await Get(admin, plan)).EnumerateArray());
        foreach (var (method, path, body) in new (HttpMethod, string, object)[]
        {
            (HttpMethod.Put, plan, new { days = new[] { Day("SIPAT pronta", second, first) } }),
            (HttpMethod.Put, $"/api/admin/sipats/{sipatId}", new { title = "Outro nome", description = (string?)null, startsAt = start, endsAt = start.AddDays(1) }),
            (HttpMethod.Post, $"/api/admin/sipats/{sipatId}/plan/copy-from/{sipatId}", new { }),
            (HttpMethod.Put, $"/api/admin/sipats/{sipatId}/audience", new { targets = Array.Empty<object>() }),
            (HttpMethod.Post, $"/api/admin/sipats/{sipatId}/plan/launch", new { }),
            (HttpMethod.Post, $"/api/admin/sipats/{sipatId}/cancel", new { }),
            (HttpMethod.Post, $"/api/admin/sipats/{sipatId}/reactivate", new { }),
            (HttpMethod.Delete, $"/api/admin/sipats/{sipatId}", new { }),
        })
        {
            var locked = await Send(admin, method, path, body, HttpStatusCode.Forbidden);
            Assert.Equal("sipat.plan_required", locked.GetProperty("code").GetString());
            Assert.Equal("Prata", locked.GetProperty("plan").GetString());
        }
        // and so is what is Diamante's: comments and ranking, for the company; the operation still moderates
        Assert.Equal("Diamante", (await Send(admin, HttpMethod.Put, "/api/admin/comments/settings", new { enabled = true }, HttpStatusCode.Forbidden)).GetProperty("plan").GetString());
        Assert.Equal("Diamante", (await Send(admin, HttpMethod.Put, "/api/admin/learning/ranking/settings",
            new { visible = true, showGroups = true, firstNameOnly = false, prize = (string?)null }, HttpStatusCode.Forbidden)).GetProperty("plan").GetString());
        Assert.False((await Get(inCompany, "/api/admin/comments")).GetProperty("inPlan").GetBoolean());
        Assert.False((await Get(admin, "/api/admin/capabilities")).GetProperty("comments").GetBoolean());
        Assert.False((await Get(admin, "/api/learning/ranking")).GetProperty("visible").GetBoolean());
        // a ready one is taken whole, dated on weekdays, and published; while one is marked as a ready SIPAT, only those are offered
        var taken = (await Send(admin, HttpMethod.Post, "/api/admin/sipats/from-ready",
            new { courseId = readySipat, startsOn = "2026-11-14", opensByDay = true }, HttpStatusCode.Created)).GetProperty("id").GetGuid();
        Assert.True(Assert.Single((await Get(admin, "/api/admin/sipat-plans")).EnumerateArray(), item => item.GetProperty("sipatEventId").GetGuid() == taken).GetProperty("opensByDay").GetBoolean());
        var takenDay = Assert.Single((await Get(admin, $"/api/admin/sipats/{taken}/plan")).EnumerateArray());
        Assert.Equal("2026-11-16", takenDay.GetProperty("date").GetString());
        Assert.Equal([first, second], takenDay.GetProperty("videoIds").EnumerateArray().Select(item => item.GetGuid()));
        await Send(admin, HttpMethod.Post, "/api/admin/sipats/from-ready", new { courseId = otherModule, startsOn = "2026-11-16" }, HttpStatusCode.BadRequest);
        // a video made private to another company is not in what this one is offered, nor in what it takes
        await SetOwnerAsync(factory, second, companyId: dashboard.EnumerateArray().Single(item => item.GetProperty("key").GetString() == "outra-regras").GetProperty("id").GetGuid());
        var offer = Assert.Single((await Get(admin, "/api/admin/sipats/ready")).EnumerateArray());
        Assert.Equal(readySipat, offer.GetProperty("courseId").GetGuid());
        Assert.Equal([first], Assert.Single(offer.GetProperty("days").EnumerateArray()).GetProperty("videoIds").EnumerateArray().Select(item => item.GetGuid()));
        var partial = (await Send(admin, HttpMethod.Post, "/api/admin/sipats/from-ready", new { courseId = readySipat, startsOn = "2026-11-16" }, HttpStatusCode.Created)).GetProperty("id").GetGuid();
        Assert.Equal([first], Assert.Single((await Get(admin, $"/api/admin/sipats/{partial}/plan")).EnumerateArray()).GetProperty("videoIds").EnumerateArray().Select(item => item.GetGuid()));
        await SetOwnerAsync(factory, second, companyId: null);
        Assert.Equal("Published", (await Get(admin, $"/api/admin/sipats/{taken}")).GetProperty("status").GetString());
        await Send(inCompany, HttpMethod.Post, $"/api/admin/sipats/{taken}/cancel", new { });
        // the editor, opened to the company: on Bronze it only looks, and the operation edits
        Assert.True((await Get(inCompany, $"/api/admin/training-editor/sipats/{sipatId}")).GetProperty("access").GetProperty("editGrid").GetBoolean());
        var editor = await Get(admin, $"/api/admin/training-editor/sipats/{sipatId}");
        var courseId = editor.GetProperty("course").GetProperty("id").GetGuid();
        Assert.False(editor.GetProperty("access").GetProperty("editGrid").GetBoolean());
        Assert.False(editor.GetProperty("access").GetProperty("editDetails").GetBoolean());
        await Send(admin, HttpMethod.Put, $"/api/admin/training-editor/courses/{courseId}", new { title = "Outro nome", description = (string?)null, status = "Draft", gamificationEnabled = false, gameType = "Quiz" }, HttpStatusCode.Forbidden);
        await Send(admin, HttpMethod.Delete, $"/api/admin/training-editor/courses/{courseId}/cover", new { }, HttpStatusCode.Forbidden);
        var structure = $"/api/admin/training-editor/courses/{courseId}/structure";
        object Lessons(params Guid[] videos) => new { lessons = new[] { new { id = (Guid?)null, title = "Dia 1", description = (string?)null, videos = videos.Select(id => new { videoId = id, title = (string?)null }).ToArray() } } };
        Assert.Equal("sipat.plan_required", (await Send(admin, HttpMethod.Put, structure, Lessons(first), HttpStatusCode.Forbidden)).GetProperty("code").GetString());
        await AssertIdentityAsync(admin, own: false);
        // the personalized certificate (the company's logo on it) is Ouro's too: below it the operation cannot set one
        var certificateLogo = $"/api/platform/companies/{companyId}/learning/certificate-logo";
        using (var refused = await Raw(operatorClient, HttpMethod.Put, certificateLogo, new { }))
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        await Send(admin, HttpMethod.Put, "/api/tenant/branding/appearance", new { primaryColor = "#123456", secondaryColor = "#FFFFFF" }, HttpStatusCode.Forbidden);

        // Prata: the grid of videos is personalized
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/companies/{companyId}/plan", new { plan = "Prata" });
        await AssertIdentityAsync(admin, own: false);
        await Send(admin, HttpMethod.Put, plan, new { days = new[] { Day("Misturado", first, other) } });
        // and edits its own training in the editor: the grid, with the videos it can use; games and questions stay for Diamante
        await Send(admin, HttpMethod.Put, structure, Lessons(first, other));
        await Send(admin, HttpMethod.Put, structure, Lessons(internalVideo), HttpStatusCode.BadRequest);
        await Send(admin, HttpMethod.Put, $"/api/admin/training-editor/courses/{courseId}/modules", new { items = Array.Empty<object>() }, HttpStatusCode.Forbidden);
        // sending its own videos is Diamante's
        var upload = new { contentType = "video/mp4", sizeBytes = 1_000L };
        Assert.Equal("sipat.plan_required", (await Send(admin, HttpMethod.Post, "/api/admin/company-videos/uploads", upload, HttpStatusCode.Forbidden)).GetProperty("code").GetString());
        Assert.False((await Get(admin, "/api/admin/company-videos/")).GetProperty("canSend").GetBoolean());
        await Send(admin, HttpMethod.Put, plan, new { days = new[] { Day("Interno", internalVideo) } }, HttpStatusCode.BadRequest);

        // Ouro: its logo and colors show
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/companies/{companyId}/plan", new { plan = "Ouro" });
        await AssertIdentityAsync(admin, own: true);
        // and the certificate logo is accepted for it (this body is not an image, so it is refused for that, not for the plan)
        using (var accepted = await Raw(operatorClient, HttpMethod.Put, certificateLogo, new { }))
            Assert.NotEqual(HttpStatusCode.Forbidden, accepted.StatusCode);

        // Diamante: its internal videos, for it only
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/companies/{companyId}/plan", new { plan = "Diamante" });
        Assert.Equal(["Ergonomia", "Higiene mental", "Vídeos da Acme"], Titles(await Get(admin, "/api/admin/sipat-catalog")));
        await Send(admin, HttpMethod.Put, plan, new { days = new[] { Day("Interno", internalVideo) } });
        await Send(admin, HttpMethod.Put, $"/api/admin/training-editor/courses/{courseId}/modules", new { items = Array.Empty<object>() });

        // its own videos: the terms once, then inside the room it has (the operation sets it)
        Assert.Equal("company_videos.terms_required", (await Send(admin, HttpMethod.Post, "/api/admin/company-videos/uploads", upload, HttpStatusCode.Conflict)).GetProperty("code").GetString());
        await Send(admin, HttpMethod.Post, "/api/admin/company-videos/terms", new { }, HttpStatusCode.NoContent);
        // asked again, it stays accepted; who accepted is in the history, once
        await Send(admin, HttpMethod.Post, "/api/admin/company-videos/terms", new { }, HttpStatusCode.NoContent);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            Assert.Equal(1, await db.AuditEntries.CountAsync(entry => entry.Action == "company.video_terms.accepted" && entry.TenantId == companyId));
        }
        await Send(admin, HttpMethod.Post, "/api/admin/company-videos/uploads", upload);
        Assert.Equal(20L * 1024 * 1024 * 1024, (await Get(admin, "/api/admin/company-videos/")).GetProperty("quotaBytes").GetInt64());
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/companies/{companyId}/video-quota", new { gigabytes = 1 });
        var tooBig = await Send(admin, HttpMethod.Post, "/api/admin/company-videos/uploads", new { contentType = "video/mp4", sizeBytes = 1_500_000_000L }, HttpStatusCode.Conflict);
        Assert.Equal("company_videos.quota_exceeded", tooBig.GetProperty("code").GetString());
        await Send(admin, HttpMethod.Put, $"/api/platform/companies/{companyId}/video-quota", new { gigabytes = 50 }, HttpStatusCode.NotFound);

        // a video a company sent is its own: on its list and in its days, and nobody else's
        Guid ownVideo, foreignVideo;
        var otherCompany = dashboard.EnumerateArray().Single(item => item.GetProperty("key").GetString() == "outra-regras").GetProperty("id").GetGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            ownVideo = await AddVideoAsync(db, "Fala do diretor da Acme");
            foreignVideo = await AddVideoAsync(db, "Vídeo da Outra");
            await db.PlatformCourseVideos.Where(video => video.Id == ownVideo).ExecuteUpdateAsync(update => update.SetProperty(video => video.OwnerTenantId, (Guid?)companyId));
            await db.PlatformCourseVideos.Where(video => video.Id == foreignVideo).ExecuteUpdateAsync(update => update.SetProperty(video => video.OwnerTenantId, (Guid?)otherCompany));
        }
        Assert.Equal(ownVideo, Assert.Single((await Get(admin, "/api/admin/company-videos/")).GetProperty("videos").EnumerateArray()).GetProperty("video").GetProperty("id").GetGuid());
        var offered = (await Get(admin, "/api/admin/sipat-catalog")).GetProperty("videos").EnumerateArray().Select(item => item.GetProperty("video").GetProperty("id").GetGuid()).ToArray();
        Assert.Contains(ownVideo, offered);
        Assert.DoesNotContain(foreignVideo, offered);
        await Send(admin, HttpMethod.Put, plan, new { days = new[] { Day("Da outra", foreignVideo) } }, HttpStatusCode.BadRequest);
        await Send(admin, HttpMethod.Put, $"/api/admin/company-videos/{ownVideo}", new { title = "Fala do diretor" }, HttpStatusCode.NoContent);
        await Send(admin, HttpMethod.Put, $"/api/admin/company-videos/{foreignVideo}", new { title = "Minha agora" }, HttpStatusCode.NotFound);
        await Send(admin, HttpMethod.Delete, $"/api/admin/company-videos/{foreignVideo}", new { }, HttpStatusCode.NotFound);
        using (var outra = Client(factory, "outra-regras.localhost"))
        {
            await Send(outra, HttpMethod.Post, "/api/identity/login", new LoginRequest("outra-admin", "AdminPassword123"), HttpStatusCode.NoContent);
            Assert.Equal(["Ergonomia", "Higiene mental"], Titles(await Get(outra, "/api/admin/sipat-catalog")));
            // another company's training is not there for it, even on the plan that edits everything
            using var foreign = await outra.GetAsync($"/api/admin/training-editor/courses/{courseId}");
            Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
            await Send(outra, HttpMethod.Put, structure, Lessons(first), HttpStatusCode.NotFound);
        }

        // a grid of its own, out for the participants, stays out when the company comes down to Bronze: from there on it is the operation's to change
        await Send(admin, HttpMethod.Put, plan, new { days = new[] { Day("Misturado", first, other) } });
        await Send(admin, HttpMethod.Post, $"/api/admin/sipats/{sipatId}/plan/launch", new { });
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/companies/{companyId}/plan", new { plan = "Bronze" });
        Assert.Equal("Published", (await Get(admin, $"/api/admin/sipats/{sipatId}")).GetProperty("status").GetString());
        await Send(admin, HttpMethod.Post, $"/api/admin/sipats/{sipatId}/plan/launch", new { }, HttpStatusCode.Forbidden);
        await Send(inCompany, HttpMethod.Put, plan, new { days = new[] { Day("Só um", first) } });
        await Send(inCompany, HttpMethod.Post, $"/api/admin/sipats/{sipatId}/plan/launch", new { });
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/companies/{companyId}/plan", new { plan = "Diamante" });
        await Send(admin, HttpMethod.Put, plan, new { days = new[] { Day("Interno", internalVideo) } });

        // back to Bronze: what goes live is what the plan allows today
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/companies/{companyId}/plan", new { plan = "Bronze" });
        await Send(inCompany, HttpMethod.Post, $"/api/admin/sipats/{sipatId}/plan/launch", new { }, HttpStatusCode.BadRequest);

        // only the operator decides whose an assunto is
        using (var denied = await Raw(admin, HttpMethod.Put, $"/api/platform/catalog/plan-subjects/courses/{internalSubject}/company", new { companyId = (Guid?)null }))
            Assert.NotEqual(HttpStatusCode.NoContent, denied.StatusCode);
        await Send(operatorClient, HttpMethod.Put, $"/api/platform/catalog/plan-subjects/courses/{internalSubject}/company", new { companyId = (Guid?)null }, HttpStatusCode.NoContent);
    }

    private static async Task SetOwnerAsync(SipatOnlineApiFactory factory, Guid videoId, Guid? companyId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        await db.PlatformCourseVideos.Where(video => video.Id == videoId).ExecuteUpdateAsync(update => update.SetProperty(video => video.OwnerTenantId, companyId));
    }
}
