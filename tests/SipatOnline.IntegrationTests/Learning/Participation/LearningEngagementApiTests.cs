using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.IntegrationTests.Learning.Participation;

/// <summary>
/// A published training from playing with its activities to the certificate with the brand of the company, issued from
/// verified coverage.
/// </summary>
public sealed class LearningEngagementApiTests : LearningEngagementScene
{
    [DockerFact]
    public async Task PublishedCourse_PlaysWithImmutableActivitiesAndIssuesBrandedCertificateFromVerifiedCoverage()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString, developmentSampleEnabled: true);
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        Assert.False(db.Database.HasPendingModelChanges());
        await db.LearningAssignments.ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, DateTimeOffset.UtcNow));
        var videoId = Guid.NewGuid();
        byte[] videoBytes = [0, 0, 0, 24, 102, 116, 121, 112, 105, 115, 111, 109, 0, 0, 0, 0];
        var storage = scope.ServiceProvider.GetRequiredService<IPlatformCourseVideoStorage>();
        await using var videoStream = new MemoryStream(videoBytes);
        Assert.True((await storage.SaveAsync(videoId, videoStream, "video/mp4", videoBytes.Length, CancellationToken.None)).IsSuccess);
        try
        {
            db.PlatformCourseVideos.Add(new PlatformCourseVideoEntity
            {
                Id = videoId,
                Title = "Vídeo da integração",
                ContentType = "video/mp4",
                SizeBytes = videoBytes.Length,
                DurationMilliseconds = 1000,
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
            using var platform = Client(factory, "ops.localhost");
            using var participant = Client(factory);
            using var admin = Client(factory);
            await Call(platform, "/api/platform/identity/login", HttpMethod.Post,
                new LoginRequest("platform-operator", "PlatformPassword123"), HttpStatusCode.NoContent);
            await Call(participant, "/api/identity/login", HttpMethod.Post,
                new LoginRequest("participant-demo", "ParticipantPassword123"), HttpStatusCode.NoContent);
            await Call(admin, "/api/identity/login", HttpMethod.Post,
                new LoginRequest("admin-root", "AdminPassword123"), HttpStatusCode.NoContent);
            var companyPath = $"/api/platform/companies/{SipatOnlineApiFactory.DefaultTenantId:D}/learning";
            var sipatId = await LaunchedTraining.CreateAsync(admin, "Treinamento integrado");
            await LaunchedTraining.SaveAsync(admin, sipatId, LaunchedTraining.Day("Dia 1", [videoId]));
            var editor = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/training-editor/sipats/{sipatId}");
            var editorPath = $"/api/admin/training-editor/courses/{editor.GetProperty("course").GetProperty("id").GetGuid()}";
            var moduleIds = new List<Guid>();
            foreach (var type in Enum.GetNames<GamificationGameType>())
            {
                var module = await Call(platform, "/api/platform/catalog/modules", HttpMethod.Post, new
                {
                    title = $"Atividade {type}",
                    gameType = type,
                    questions = new[] { new { text = "Qual a resposta?", options = new[] { "Segura", "Insegura" }, correctIndex = 0 } },
                    content = new
                    {
                        imageUrl = "/risk-scene.svg",
                        columns = 2,
                        items = new[] { "[Planejar] a tarefa", "[Executar] com calma" },
                        pairs = new[] { new { first = "EPI", second = "Proteção" }, new { first = "Piso", second = "Sinalização" } },
                        risks = new[] { new { label = "Cabo", x = 10, y = 10, width = 20, height = 20 } },
                        cards = new[]
                        {
                            new { text = "Usar o cinto em altura", safe = true, explanation = (string?)"Evita quedas." },
                            new { text = "Correr na escada", safe = false, explanation = (string?)null },
                            new { text = "Sinalizar o piso molhado", safe = true, explanation = (string?)"Previne escorregões." }
                        },
                        groups = new[] { new { label = "Mãos", items = new[] { "Luva", "Creme" } }, new { label = "Pés", items = new[] { "Botina" } } }
                    }
                }, HttpStatusCode.Created);
                Assert.Equal(type, module.GetProperty("gameType").GetString());
                moduleIds.Add(module.GetProperty("id").GetGuid());
            }
            await Call(platform, "/api/platform/catalog/modules", HttpMethod.Post, new
            {
                title = "Risco inválido",
                gameType = "RiskSpotting",
                questions = Array.Empty<object>(),
                content = new
                {
                    imageUrl = "/risk-scene.svg",
                    columns = 2,
                    risks = new[] { new { label = "Fora da imagem", x = 90, y = 10, width = 20, height = 20 } }
                }
            }, HttpStatusCode.BadRequest);
            await Call(platform, "/api/platform/catalog/modules", HttpMethod.Post, new
            {
                title = "Poucas cartas",
                gameType = "SafeOrRisky",
                questions = Array.Empty<object>(),
                content = new { columns = 2, cards = new[] { new { text = "Só uma", safe = true } } }
            }, HttpStatusCode.BadRequest);
            // as many as a day takes open before the video; the others come in the middle of it, and the first one again
            await Call(admin, $"{editorPath}/modules", HttpMethod.Put,
                new { items = moduleIds.Take(5).Select(id => new { moduleId = id, afterVideoCount = 0 }) });
            Guid[] placed = [.. moduleIds, moduleIds[0]];
            await Call(admin, $"{editorPath}/videos/{videoId}/checkpoints", HttpMethod.Put,
                new { items = placed.Skip(5).Select((id, order) => new { moduleId = id, timeMilliseconds = 100 * (order + 1) }) });
            await LaunchedTraining.LaunchAsync(admin, sipatId);
            var trackId = Assert.Single(await LaunchedTraining.TracksAsync(factory.Services, sipatId));
            await LaunchedTraining.LaunchAsync(admin, sipatId);
            Assert.Equal([trackId], await LaunchedTraining.TracksAsync(factory.Services, sipatId));
            var activities = await participant.GetFromJsonAsync<JsonElement>($"/api/learning/tracks/{trackId}/activities");
            Assert.Equal(placed, activities.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("module").GetProperty("id").GetGuid()));
            await Call(participant, $"/api/learning/tracks/{trackId}/activities/placement-0/outcome", HttpMethod.Put, new { outcome = "completed" });
            await Call(participant, $"/api/learning/tracks/{trackId}/activities/placement-0/outcome", HttpMethod.Put, new { outcome = "skipped" });
            await Call(participant, $"/api/learning/tracks/{trackId}/activities/placement-0/outcome", HttpMethod.Put,
                new { outcome = "forged" }, HttpStatusCode.BadRequest);
            await Call(participant, $"/api/learning/tracks/{trackId}/activities/not-an-activity/outcome", HttpMethod.Put,
                new { outcome = "completed" }, HttpStatusCode.BadRequest);
            activities = await participant.GetFromJsonAsync<JsonElement>($"/api/learning/tracks/{trackId}/activities");
            Assert.Equal("completed", activities.GetProperty("items")[0].GetProperty("outcome").GetString());
            await Call(platform, $"/api/platform/catalog/modules/{moduleIds[0]}", HttpMethod.Put, new
            {
                title = "Alterado no catálogo",
                gameType = "Quiz",
                questions = new[] { new { text = "Nova questão", options = new[] { "A", "B" }, correctIndex = 1 } }
            });
            activities = await participant.GetFromJsonAsync<JsonElement>($"/api/learning/tracks/{trackId}/activities");
            Assert.Equal("Atividade Quiz", activities.GetProperty("items")[0].GetProperty("module").GetProperty("title").GetString());

            var logoPath = $"{companyPath}/certificate-logo";
            using (var denied = await participant.GetAsync(logoPath)) Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
            using (var invalid = await UploadLogo(platform, logoPath, Encoding.UTF8.GetBytes("<svg/>"))) Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            using (var oversized = await UploadLogo(platform, logoPath, new byte[256 * 1024 + 1])) Assert.Equal(HttpStatusCode.RequestEntityTooLarge, oversized.StatusCode);
            await Call(participant, $"/api/learning/sipats/{sipatId}/certificate", HttpMethod.Post, new { }, HttpStatusCode.Conflict);
            using (var uploaded = await UploadLogo(platform, logoPath, Logo)) Assert.Equal(HttpStatusCode.OK, uploaded.StatusCode);
            using (var logoResponse = await platform.GetAsync($"{logoPath}/image")) Assert.Equal(Logo, await logoResponse.Content.ReadAsByteArrayAsync());
            await Call(participant, $"/api/learning/sipats/{sipatId}/certificate", HttpMethod.Post, new { }, HttpStatusCode.Conflict);
            var experience = await participant.GetFromJsonAsync<JsonElement>($"/api/learning/tracks/{trackId}");
            var lessonId = experience.GetProperty("lessons")[0].GetProperty("id").GetGuid();
            using (var rangeRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/learning/lessons/{lessonId}/media"))
            {
                rangeRequest.Headers.Range = new RangeHeaderValue(0, 7);
                using var media = await participant.SendAsync(rangeRequest);
                Assert.Equal(HttpStatusCode.PartialContent, media.StatusCode);
                Assert.Equal("video/mp4", media.Content.Headers.ContentType?.MediaType);
                Assert.Equal(videoBytes[..8], await media.Content.ReadAsByteArrayAsync());
            }
            // the company admin also takes the trainings, so it plays the media too
            using (var adminMedia = await admin.GetAsync($"/api/learning/lessons/{lessonId}/media")) Assert.Equal(HttpStatusCode.OK, adminMedia.StatusCode);
            var playback = await Call(participant, $"/api/learning/tracks/{trackId}/lessons/{lessonId}/playback", HttpMethod.Post, new { });
            var sessionId = playback.GetProperty("sessionId").GetGuid();
            await Call(participant, $"/api/learning/tracks/{trackId}/lessons/{lessonId}/ranges", HttpMethod.Post,
                new { sessionId, startMilliseconds = 0, endMilliseconds = 899, positionMilliseconds = 899 });
            await Call(participant, $"/api/learning/sipats/{sipatId}/certificate", HttpMethod.Post, new { }, HttpStatusCode.Conflict);
            var completed = await Call(participant, $"/api/learning/tracks/{trackId}/lessons/{lessonId}/ranges", HttpMethod.Post,
                new { sessionId, startMilliseconds = 899, endMilliseconds = 900, positionMilliseconds = 900 });
            Assert.True(completed.GetProperty("isCompleted").GetBoolean());
            using (var restored = await UploadLogo(platform, logoPath, Logo)) Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
            var issues = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ =>
                Call(participant, $"/api/learning/sipats/{sipatId}/certificate", HttpMethod.Post, new { })));
            var certificateId = issues[0].GetProperty("id").GetGuid();
            Assert.All(issues, item => Assert.Equal(certificateId, item.GetProperty("id").GetGuid()));
            Assert.Equal("Integration Test", issues[0].GetProperty("companyName").GetString());
            Assert.False(issues[0].TryGetProperty("companyLogo", out _));
            using var pdfResponse = await participant.GetAsync($"/api/learning/certificates/{certificateId}/pdf");
            Assert.Equal(HttpStatusCode.OK, pdfResponse.StatusCode);
            Assert.Equal("application/pdf", pdfResponse.Content.Headers.ContentType?.MediaType);
            var pdfBytes = await pdfResponse.Content.ReadAsByteArrayAsync();
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
            using var pdfStream = new MemoryStream(pdfBytes);
            using var pdf = PdfReader.Open(pdfStream, PdfDocumentOpenMode.Import);
            Assert.Single(pdf.Pages);
            Assert.Contains(pdf.Internals.GetAllObjects().OfType<PdfDictionary>(),
                item => item.Elements.GetName("/Subtype") == "/Image" && item.Elements.GetInteger("/Width") == 1);
            using (var accessible = await admin.GetAsync($"/api/learning/certificates/{certificateId}/pdf")) Assert.Equal(HttpStatusCode.OK, accessible.StatusCode);
            using (var missing = await participant.GetAsync($"/api/learning/certificates/{Guid.NewGuid()}/pdf")) Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PlatformIdentityUser>>();
            await CreateParticipant(users, SipatOnlineApiFactory.DefaultTenantId, "another-participant");
            using var another = Client(factory);
            await Call(another, "/api/identity/login", HttpMethod.Post,
                new LoginRequest("another-participant", "ParticipantPassword123"), HttpStatusCode.NoContent);
            using (var denied = await another.GetAsync($"/api/learning/certificates/{certificateId}/pdf")) Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
            using (var denied = await another.GetAsync($"/api/learning/lessons/{lessonId}/media")) Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
            using (var denied = await another.GetAsync($"/api/learning/tracks/{trackId}/activities")) Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
            var otherTenantId = Guid.NewGuid();
            db.Tenants.Add(new TenantEntity
            {
                Id = otherTenantId,
                Key = "another-company",
                Name = "Another Company",
                PrimaryColor = "#123456",
                SecondaryColor = "#654321",
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
            await CreateParticipant(users, otherTenantId, "another-tenant-participant");
            using var otherTenant = Client(factory, "another-company.localhost");
            await Call(otherTenant, "/api/identity/login", HttpMethod.Post,
                new LoginRequest("another-tenant-participant", "ParticipantPassword123"), HttpStatusCode.NoContent);
            using (var denied = await otherTenant.GetAsync($"/api/learning/certificates/{certificateId}/pdf")) Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
            using (var denied = await otherTenant.GetAsync($"/api/learning/lessons/{lessonId}/media")) Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
            using (var denied = await otherTenant.GetAsync($"/api/learning/tracks/{trackId}/activities")) Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
            await using var alternativeLogo = typeof(LearningEngagementApiTests).Assembly.GetManifestResourceStream(
                "SipatOnline.IntegrationTests.Assets.other-logo.png")!;
            using var logoBuffer = new MemoryStream();
            await alternativeLogo.CopyToAsync(logoBuffer);
            using (var changed = await UploadLogo(platform, logoPath, logoBuffer.ToArray())) Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
            var storedJson = await db.ParticipationCertificates.AsNoTracking().Select(item => item.SnapshotJson).SingleAsync();
            using var snapshot = JsonDocument.Parse(storedJson);
            Assert.Equal(Convert.ToBase64String(Logo), snapshot.RootElement.GetProperty("companyLogo").GetProperty("data").GetString());
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
            var afterRestart = await participant.GetFromJsonAsync<JsonElement>($"/api/learning/tracks/{trackId}");
            Assert.True(afterRestart.GetProperty("lessons")[0].GetProperty("isCompleted").GetBoolean());
            Assert.Equal(900, afterRestart.GetProperty("lessons")[0].GetProperty("lastPlaybackPositionMilliseconds").GetInt64());
            Assert.Equal(1, await db.ParticipationCertificates.CountAsync());

            // a dated day in the list of the participant; launched again, it is brought to what the training has now
            const string dayTitle = "Dia 1 · Segurança no chão de fábrica";
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var datedId = await LaunchedTraining.CreateAsync(admin, "SIPAT com data");
            var day = (await LaunchedTraining.SaveAsync(admin, datedId,
                LaunchedTraining.Day(dayTitle, [videoId], date: today, subject: "Segurança", gameIds: [moduleIds[0]])))[0];
            Assert.Equal(dayTitle, day.GetProperty("title").GetString());
            Assert.Equal(today.ToString("O"), day.GetProperty("date").GetString());
            var dayId = day.GetProperty("id").GetGuid();
            Assert.NotEqual(Guid.Empty, dayId);
            foreach (var refused in new[] { LaunchedTraining.Day("Dia 1", [videoId, videoId]), LaunchedTraining.Day("  ", [videoId]) })
                await Call(admin, $"/api/admin/sipats/{datedId}/plan", HttpMethod.Put, new { days = new[] { refused } }, HttpStatusCode.BadRequest);
            var applied = await LaunchedTraining.LaunchAsync(admin, datedId);
            Assert.Equal(1, applied.GetProperty("days").GetInt32());
            Assert.Equal(1, applied.GetProperty("created").GetInt32());
            var reapplied = await LaunchedTraining.LaunchAsync(admin, datedId);
            Assert.Equal(0, reapplied.GetProperty("created").GetInt32());
            Assert.Equal(1, reapplied.GetProperty("updated").GetInt32());
            var dayCard = (await participant.GetFromJsonAsync<JsonElement>("/api/learning/tracks")).EnumerateArray()
                .Single(card => card.GetProperty("dayTitle").GetString() == dayTitle);
            Assert.Equal(dayTitle, dayCard.GetProperty("title").GetString());
            Assert.Equal(1, dayCard.GetProperty("dayPosition").GetInt32());
            Assert.Equal(today.ToString("O"), dayCard.GetProperty("dayDate").GetString());
            Assert.Equal(1, dayCard.GetProperty("lessonCount").GetInt32());
            Assert.Equal(1000, dayCard.GetProperty("durationMilliseconds").GetInt64());
            var dayTrackId = dayCard.GetProperty("id").GetGuid();
            var dayActivities = await participant.GetFromJsonAsync<JsonElement>($"/api/learning/tracks/{dayTrackId}/activities");
            Assert.Equal(moduleIds[0], dayActivities.GetProperty("items")[0].GetProperty("module").GetProperty("id").GetGuid());
            // the day goes to yesterday, in a training that runs past it
            await Call(admin, $"/api/admin/sipats/{datedId}/plan", HttpMethod.Put, new
            {
                days = new[] { LaunchedTraining.Day("Dia 1 · Saúde", [videoId], dayId, today.AddDays(-1), "Saúde") },
                endsOn = today.AddDays(1),
                setLimit = true
            });
            await LaunchedTraining.LaunchAsync(admin, datedId);
            var renamed = (await participant.GetFromJsonAsync<JsonElement>("/api/learning/tracks")).EnumerateArray()
                .Single(card => card.GetProperty("id").GetGuid() == dayTrackId);
            Assert.Equal("Dia 1 · Saúde", renamed.GetProperty("dayTitle").GetString());
            Assert.Equal(today.AddDays(-1).ToString("O"), renamed.GetProperty("dayDate").GetString());
            await LaunchedTraining.LaunchAsync(admin, Guid.NewGuid(), HttpStatusCode.NotFound);
            await LaunchedTraining.LaunchAsync(participant, datedId, HttpStatusCode.Forbidden);
        }
        finally { await storage.DeleteAsync(videoId, CancellationToken.None); }
    }

    private static HttpClient Client(SipatOnlineApiFactory factory, string host = "integration-test.localhost") =>
        factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"https://{host}"),
            AllowAutoRedirect = false
        });

    private static async Task<JsonElement> Call(HttpClient client, string path, HttpMethod method, object body,
        HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", await Token(client));
        using var response = await client.SendAsync(request);
        Assert.True(response.StatusCode == expected, $"{path}: expected {expected}, received {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        if (expected == HttpStatusCode.NoContent) return default;
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.Clone();
    }
}
