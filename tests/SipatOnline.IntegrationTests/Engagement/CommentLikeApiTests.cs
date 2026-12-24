using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.IntegrationTests.Engagement;

/// <summary>
/// The likes of a comment count once, follow the comment and reach the operation.
/// </summary>
public sealed class CommentLikeApiTests : VideoLikeScene
{
    [DockerFact]
    public async Task CommentLikes_CountOnce_FollowTheComment_AndReachTheOperation()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        var plant = await scenario.UnitAsync("Fábrica");
        var office = await scenario.UnitAsync("Escritório");
        await scenario.PersonAsync("ana", plant);
        await scenario.PersonAsync("beto", plant);
        await scenario.PersonAsync("davi", plant);
        await scenario.PersonAsync("carla", office);
        var training = await scenario.TrainingAsync("SIPAT", days: 1);
        await scenario.AudienceAsync(training, [(plant, null)]);
        await scenario.LaunchAsync(training);
        var (trackId, lessonId) = await FirstLessonAsync(factory, training);
        var comments = $"/api/learning/tracks/{trackId}/lessons/{lessonId}/comments";
        using var ana = await SignInAsync(factory, "ana");
        using var beto = await SignInAsync(factory, "beto");
        using var davi = await SignInAsync(factory, "davi");
        using var carla = await SignInAsync(factory, "carla");
        using var operation = await SignInAsync(factory, "platform-operator", "PlatformPassword123", "ops.localhost");

        var first = (await SendAsync(ana, comments, new { text = "Usem o protetor auricular" })).GetProperty("id").GetInt64();
        var second = (await SendAsync(davi, comments, new { text = "Bom lembrete" })).GetProperty("id").GetInt64();
        var reply = (await SendAsync(beto, comments, new { text = "Sempre!", parentId = first })).GetProperty("id").GetInt64();
        var fresh = Assert.Single((await GetAsync(beto, comments)).GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetInt64() == first);
        Assert.Equal(0, fresh.GetProperty("likes").GetInt32());
        Assert.False(fresh.GetProperty("liked").GetBoolean());

        // many taps at once are one like; one's own comment can be liked too; an answer is liked like a comment
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => SendAsync(beto, $"/api/learning/comments/{first}/like", new { liked = true }, HttpMethod.Put)));
        Assert.Equal(2, (await SendAsync(ana, $"/api/learning/comments/{first}/like", new { liked = true }, HttpMethod.Put)).GetProperty("likes").GetInt32());
        Assert.Equal(1, (await SendAsync(ana, $"/api/learning/comments/{reply}/like", new { liked = true }, HttpMethod.Put)).GetProperty("likes").GetInt32());
        await SendAsync(davi, $"/api/learning/comments/{second}/like", new { liked = true }, HttpMethod.Put);
        // taking back a like that was never given, twice, changes nothing
        Assert.Equal(1, (await SendAsync(davi, $"/api/learning/comments/{reply}/like", new { liked = false }, HttpMethod.Put)).GetProperty("likes").GetInt32());
        Assert.Equal(1, (await SendAsync(davi, $"/api/learning/comments/{reply}/like", new { liked = false }, HttpMethod.Put)).GetProperty("likes").GetInt32());

        var page = await GetAsync(beto, comments);
        var top = Assert.Single(page.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetInt64() == first);
        Assert.Equal(2, top.GetProperty("likes").GetInt32());
        Assert.True(top.GetProperty("liked").GetBoolean());
        Assert.Equal(1, Assert.Single(top.GetProperty("replies").EnumerateArray()).GetProperty("likes").GetInt32());
        Assert.False(Assert.Single(top.GetProperty("replies").EnumerateArray()).GetProperty("liked").GetBoolean());
        Assert.True(Assert.Single((await GetAsync(ana, $"/api/learning/comments/{first}/replies")).EnumerateArray()).GetProperty("liked").GetBoolean());

        // who does not have the training, another company, or a comment that does not exist
        await SendAsync(operation, "/api/platform/companies",
            new CreateTenantRequest("outra-empresa", "Outra Empresa", "outra-admin", "Admin Outra", "AdminPassword123", "Diamante"), expected: HttpStatusCode.Created);
        using var other = await SignInAsync(factory, "outra-admin", "AdminPassword123", "outra-empresa.localhost");
        foreach (var outsider in new[] { carla, other })
            await SendAsync(outsider, $"/api/learning/comments/{first}/like", new { liked = true }, HttpMethod.Put, HttpStatusCode.NotFound);
        await SendAsync(ana, "/api/learning/comments/999999/like", new { liked = true }, HttpMethod.Put, HttpStatusCode.NotFound);

        // the operation: the total, the ranking (answers included, marked) and each conversation with its likes
        var report = await GetAsync(operation, "/api/platform/video-likes");
        Assert.Equal(4, report.GetProperty("commentLikes").GetInt32());
        Assert.Equal(2, report.GetProperty("comments").GetInt32());
        Assert.Equal(1, report.GetProperty("replies").GetInt32());
        // every company side by side, the one with nothing written too; only for the operation
        var companies = (await GetAsync(operation, "/api/platform/comments")).EnumerateArray().ToArray();
        Assert.Equal(2, Assert.Single(companies, item => item.GetProperty("id").GetGuid() == SipatOnlineApiFactory.DefaultTenantId).GetProperty("comments").GetInt32());
        var silent = Assert.Single(companies, item => item.GetProperty("name").GetString() == "Outra Empresa");
        Assert.Equal((0, 0, true), (silent.GetProperty("comments").GetInt32(), silent.GetProperty("reported").GetInt32(), silent.GetProperty("enabled").GetBoolean()));
        await GetAsync(other, "/api/platform/comments", HttpStatusCode.NotFound);
        var ranking = report.GetProperty("topComments").EnumerateArray().ToArray();
        Assert.Equal(3, ranking.Length);
        Assert.Equal("Usem o protetor auricular", ranking[0].GetProperty("body").GetString());
        Assert.Equal(2, ranking[0].GetProperty("likes").GetInt32());
        Assert.False(ranking[0].GetProperty("answer").GetBoolean());
        Assert.True(Assert.Single(ranking, item => item.GetProperty("body").GetString() == "Sempre!").GetProperty("answer").GetBoolean());
        Assert.False(string.IsNullOrEmpty(ranking[0].GetProperty("video").GetString()));
        string reference;
        await using (var scope = factory.Services.CreateAsyncScope())
            reference = (await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().VideoComments.AsNoTracking().FirstAsync()).VideoReference;
        var conversation = await GetAsync(operation, $"/api/platform/video-likes/conversation?reference={Uri.EscapeDataString(reference)}");
        var thread = Assert.Single(conversation.GetProperty("comments").EnumerateArray(), item => item.GetProperty("body").GetString() == "Usem o protetor auricular");
        Assert.Equal(2, thread.GetProperty("likes").GetInt32());
        Assert.Equal(1, Assert.Single(thread.GetProperty("replies").EnumerateArray()).GetProperty("likes").GetInt32());

        // a comment taken back: its answers leave the sight with it, and neither is liked nor counted any more
        await SendAsync(ana, $"/api/learning/comments/{first}/remove", new { }, expected: HttpStatusCode.NoContent);
        await SendAsync(ana, $"/api/learning/comments/{reply}/like", new { liked = true }, HttpMethod.Put, HttpStatusCode.NotFound);
        await SendAsync(beto, $"/api/learning/comments/{first}/like", new { liked = false }, HttpMethod.Put, HttpStatusCode.NotFound);
        // (the operation's view is kept for a few seconds: the company filter asks it fresh)
        report = await GetAsync(operation, $"/api/platform/video-likes?companyId={SipatOnlineApiFactory.DefaultTenantId}");
        Assert.Equal(1, report.GetProperty("commentLikes").GetInt32());
        Assert.Equal(0, report.GetProperty("replies").GetInt32());
        Assert.Equal("Bom lembrete", Assert.Single(report.GetProperty("topComments").EnumerateArray()).GetProperty("body").GetString());

        // a serious report hides a comment at once: it cannot be liked while it is out of sight
        await SendAsync(beto, $"/api/learning/comments/{second}/report", new { category = "racismo" }, expected: HttpStatusCode.NoContent);
        await SendAsync(ana, $"/api/learning/comments/{second}/like", new { liked = true }, HttpMethod.Put, HttpStatusCode.NotFound);

        // the time that erases the comments takes their likes, except what is kept as evidence
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            await new CommentRetention(db, new ChatOptions()).PurgeAsync(DateTimeOffset.UtcNow.AddDays(181), CancellationToken.None);
            var left = await db.VideoComments.AsNoTracking().Select(item => item.Id).ToListAsync();
            Assert.Equal(second, Assert.Single(left));
            Assert.All(await db.CommentLikes.AsNoTracking().ToListAsync(), item => Assert.Equal(second, item.CommentId));
        }
    }
}
