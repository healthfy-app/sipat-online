using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.CompanyTrainings;

/// <summary>A training from the moment it goes out to the moment it is deleted, as its administrator does it.</summary>
public sealed class TrainingLifeTests
{
    /// <summary>
    /// Two administrators, or one pressing twice, put the training out at the same moment. Before, the second found the days
    /// being made and got a 500.
    /// </summary>
    [DockerFact]
    public async Task Launched_twice_at_the_same_moment_it_goes_out_once()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await scenario.PersonAsync("ana");
        var training = await scenario.TrainingAsync("SIPAT", days: 2);

        var launches = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ =>
            scenario.Send(HttpMethod.Post, $"/api/admin/sipats/{training}/plan/launch", new { })));

        Assert.Equal(2, launches.Sum(launch => launch.GetProperty("created").GetInt32()));
        Assert.Equal(2, await scenario.DaysAsync("ana", training));
    }

    [DockerFact]
    public async Task Deleted_it_takes_its_comments_and_likes_and_those_of_no_other()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await scenario.PersonAsync("ana");
        using var ana = await scenario.SignInAsync("ana");
        var gone = await scenario.TrainingAsync("SIPAT que sai", days: 1);
        var stays = await scenario.TrainingAsync("SIPAT que fica", days: 1);
        foreach (var training in new[] { gone, stays })
        {
            await scenario.LaunchAsync(training);
            var (track, lesson) = await scenario.FirstLessonAsync(training);
            var path = $"/api/learning/tracks/{track}/lessons/{lesson}";
            await TrainingAudienceScenario.SendAs(ana, HttpMethod.Post, $"{path}/comments", new { text = "Muito bom o conteúdo" });
            await TrainingAudienceScenario.SendAs(ana, HttpMethod.Put, $"{path}/like", new { liked = true });
        }

        await scenario.Send(HttpMethod.Delete, $"/api/admin/sipats/{gone}", new { }, HttpStatusCode.NoContent);

        await using var scope = scenario.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        Assert.Equal([stays], await db.VideoComments.Select(comment => comment.SipatEventId).ToListAsync());
        Assert.Equal([stays], await db.VideoLikes.Select(like => like.SipatEventId).ToListAsync());
        Assert.False(await db.LearningTracks.AnyAsync(track => track.SipatEventId == gone));
    }
}
