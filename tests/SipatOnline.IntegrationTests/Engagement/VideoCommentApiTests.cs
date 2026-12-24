using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;
using SipatOnline.Infrastructure.Persistence.Learning.Distribution;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.IntegrationTests.Engagement;

/// <summary>
/// A comment belongs to the video of the training, and only who has it reaches them.
/// </summary>
public sealed class VideoCommentApiTests : VideoCommentScene
{
    [DockerFact]
    public async Task Comments_BelongToTheVideoOfTheTraining_AndOnlyWhoHasItReachesThem()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        var plant = await scenario.UnitAsync("Fábrica");
        var office = await scenario.UnitAsync("Escritório");
        await scenario.PersonAsync("ana", plant);
        await scenario.PersonAsync("beto", plant);
        await scenario.PersonAsync("carla", office);
        var training = await scenario.TrainingAsync("SIPAT", days: 1);
        await scenario.AudienceAsync(training, [(plant, null)]);
        await scenario.LaunchAsync(training);
        var (trackId, lessonId) = await FirstLessonAsync(factory, training);
        var comments = $"/api/learning/tracks/{trackId}/lessons/{lessonId}/comments";
        using var ana = await SignInAsync(factory, "ana");
        using var beto = await SignInAsync(factory, "beto");
        using var carla = await SignInAsync(factory, "carla");

        var empty = await GetAsync(ana, comments);
        Assert.True(empty.GetProperty("available").GetBoolean());
        Assert.Equal(0, empty.GetProperty("total").GetInt32());

        // written, read by a colleague, answered; an answer to an answer joins the same conversation
        var first = await SendAsync(ana, comments, new { text = "  Muito bom o conteúdo  " });
        var firstId = first.GetProperty("id").GetInt64();
        Assert.Equal("Muito bom o conteúdo", first.GetProperty("body").GetString());
        Assert.Equal(firstId, (await SendAsync(ana, comments, new { text = "Muito bom o conteúdo" })).GetProperty("id").GetInt64());
        var reply = await SendAsync(beto, comments, new { text = "Concordo", parentId = firstId });
        await SendAsync(ana, comments, new { text = "Valeu", parentId = reply.GetProperty("id").GetInt64() });
        var page = await GetAsync(beto, comments);
        Assert.Equal(1, page.GetProperty("total").GetInt32());
        var shown = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal("ana", shown.GetProperty("author").GetString());
        Assert.False(shown.GetProperty("mine").GetBoolean());
        Assert.Equal(2, shown.GetProperty("replyCount").GetInt32());
        Assert.Equal(["Concordo", "Valeu"], shown.GetProperty("replies").EnumerateArray().Select(item => item.GetProperty("body").GetString()));
        Assert.Equal(2, (await GetAsync(beto, $"/api/learning/comments/{firstId}/replies")).GetArrayLength());

        // each person's own page depends on nothing else: the chat of this company is off
        var profile = await GetAsync(ana, "/api/profile");
        Assert.Equal("ana", profile.GetProperty("name").GetString());
        Assert.Equal("Fábrica", profile.GetProperty("unit").GetString());
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("picture").ValueKind);

        // what is refused, and why
        Assert.Equal("comments.empty", await CodeAsync(ana, comments, new { text = " ​ " }, HttpStatusCode.BadRequest));
        Assert.Equal("comments.too_long", await CodeAsync(ana, comments, new { text = string.Concat(Enumerable.Repeat("ab", 501)) }, HttpStatusCode.BadRequest));
        Assert.Equal("comments.unsafe", await CodeAsync(ana, comments, new { text = "veja em www.golpe.com" }, HttpStatusCode.UnprocessableEntity));
        Assert.Equal("comments.not_found", await CodeAsync(ana, comments, new { text = "Oi", parentId = 999_999 }, HttpStatusCode.NotFound));
        using var operation = await SignInAsync(factory, "platform-operator", "PlatformPassword123", "ops.localhost");
        await SendAsync(operation, "/api/platform/chat/words", new { words = new[] { "bobagem" } });
        Assert.Equal("comments.word.blocked", await CodeAsync(beto, comments, new { text = "que b0b4gem" }, HttpStatusCode.UnprocessableEntity));

        // a colleague of the same company without the training, and someone of another company, reach nothing of it
        await SendAsync(operation, "/api/platform/companies",
            new CreateTenantRequest("outra-empresa", "Outra Empresa", "outra-admin", "Admin Outra", "AdminPassword123", "Diamante"), expected: HttpStatusCode.Created);
        using var other = await SignInAsync(factory, "outra-admin", "AdminPassword123", "outra-empresa.localhost");
        foreach (var outsider in new[] { carla, other })
        {
            await GetAsync(outsider, comments, HttpStatusCode.NotFound);
            await GetAsync(outsider, $"/api/learning/comments/{firstId}/replies", HttpStatusCode.NotFound);
            await SendAsync(outsider, comments, new { text = "Oi" }, expected: HttpStatusCode.NotFound);
            await SendAsync(outsider, $"/api/learning/comments/{firstId}/report", new { category = "racismo" }, expected: HttpStatusCode.NotFound);
            await SendAsync(outsider, $"/api/learning/comments/{firstId}/remove", new { }, expected: HttpStatusCode.NotFound);
        }

        await SendAsync(other, $"/api/admin/comments/{firstId}/remove", new { }, expected: HttpStatusCode.NotFound);
        Assert.Empty((await GetAsync(other, "/api/admin/comments")).GetProperty("items").EnumerateArray());
        await GetAsync(ana, "/api/admin/comments", HttpStatusCode.Forbidden);

        // the day published again gives the lesson another id: the comments are still under the video
        var renewed = await RenewLessonAsync(factory, lessonId);
        comments = $"/api/learning/tracks/{trackId}/lessons/{renewed}/comments";
        Assert.Equal(1, (await GetAsync(ana, comments)).GetProperty("total").GetInt32());

        // the comments are Diamante's: on another plan nobody reads or writes them, and they are back with the plan
        await SetPlanAsync(factory, CompanyPlan.Ouro);
        Assert.False((await GetAsync(ana, comments)).GetProperty("available").GetBoolean());
        await SendAsync(ana, comments, new { text = "Alguém aí?" }, expected: HttpStatusCode.Forbidden);
        await scenario.Send(HttpMethod.Put, "/api/admin/comments/settings", new { enabled = true }, HttpStatusCode.Forbidden);
        await SetPlanAsync(factory, CompanyPlan.Diamante);
        Assert.Equal(1, (await GetAsync(ana, comments)).GetProperty("total").GetInt32());

        // only the author takes their own words back; the answers go with the comment
        await SendAsync(beto, $"/api/learning/comments/{firstId}/remove", new { }, expected: HttpStatusCode.Forbidden);
        await SendAsync(ana, $"/api/learning/comments/{firstId}/remove", new { }, expected: HttpStatusCode.NoContent);
        Assert.Equal(0, (await GetAsync(beto, comments)).GetProperty("total").GetInt32());
        await GetAsync(beto, $"/api/learning/comments/{firstId}/replies", HttpStatusCode.NotFound);
        var mine = await GetAsync(ana, "/api/privacy/my-data");
        Assert.Contains(mine.GetProperty("comentariosNosVideos").EnumerateArray(), item => item.GetProperty("texto").GetString() == "Muito bom o conteúdo" && item.GetProperty("removido").GetBoolean());

        // a long list comes a page at a time, the newest first
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var model = await db.VideoComments.AsNoTracking().FirstAsync();
            db.VideoComments.AddRange(Enumerable.Range(1, 13).Select(number => new VideoCommentEntity
            {
                TenantId = model.TenantId,
                SipatEventId = model.SipatEventId,
                VideoReference = model.VideoReference,
                VideoTitle = model.VideoTitle,
                AuthorId = model.AuthorId,
                Body = $"Comentário {number}",
                SentAt = DateTimeOffset.UtcNow
            }));
            await db.SaveChangesAsync();
        }

        var newest = await GetAsync(beto, comments);
        Assert.Equal(13, newest.GetProperty("total").GetInt32());
        Assert.True(newest.GetProperty("more").GetBoolean());
        var items = newest.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(10, items.Length);
        var rest = await GetAsync(beto, $"{comments}?before={items[^1].GetProperty("id").GetInt64()}");
        Assert.Equal(3, rest.GetProperty("items").GetArrayLength());
        Assert.False(rest.GetProperty("more").GetBoolean());
    }

    /// <summary>What publishing a day again does to a lesson nobody started: the same video, in a new row.</summary>
    private static async Task<Guid> RenewLessonAsync(SipatOnlineApiFactory factory, Guid lessonId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var old = await db.LearningLessons.SingleAsync(item => item.Id == lessonId);
        db.LearningLessons.Remove(old);
        await db.SaveChangesAsync();
        var renewed = new LearningLessonEntity
        {
            Id = Guid.NewGuid(),
            TenantId = old.TenantId,
            TrackId = old.TrackId,
            RevisionId = old.RevisionId,
            Title = old.Title,
            Position = old.Position,
            ProviderAssetReference = old.ProviderAssetReference,
            DurationMilliseconds = old.DurationMilliseconds
        };
        db.LearningLessons.Add(renewed);
        await db.SaveChangesAsync();
        return renewed.Id;
    }

    private static async Task SetPlanAsync(SipatOnlineApiFactory factory, CompanyPlan plan)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        await db.Tenants.Where(company => company.Id == SipatOnlineApiFactory.DefaultTenantId)
            .ExecuteUpdateAsync(update => update.SetProperty(company => company.Plan, (int)plan));
    }
}
