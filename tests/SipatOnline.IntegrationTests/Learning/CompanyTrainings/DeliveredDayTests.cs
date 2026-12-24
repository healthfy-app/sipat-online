using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Learning.Participation;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.CompanyTrainings;

/// <summary>What a change to the videos of a training takes with it.</summary>
public sealed class DeliveredDayTests
{
    [DockerFact]
    public async Task A_day_nobody_started_has_the_videos_it_has_now_and_the_one_that_stays_is_the_same_lesson()
    {
        await using var scenario = await BonusLessonScenario.StartEmptyAsync();
        var a = await scenario.SeedHouseVideoAsync("Vídeo A");
        var b = await scenario.SeedHouseVideoAsync("Vídeo B");
        var c = await scenario.SeedHouseVideoAsync("Vídeo C");
        await scenario.PlaceCheckpointAsync(a);
        await scenario.ApplyDayAsync(a, b);
        var before = await scenario.LessonIdsAsync();

        Assert.Equal(1, (await scenario.ApplyDayAsync(b, c)).GetProperty("updated").GetInt32());

        var lessons = (await scenario.Experience()).GetProperty("lessons").EnumerateArray().ToArray();
        Assert.Equal(["Vídeo B", "Vídeo C"], lessons.Select(lesson => lesson.GetProperty("title").GetString()));
        Assert.Equal([1, 2], lessons.Select(lesson => lesson.GetProperty("position").GetInt32()));
        // whoever has the page open on B goes on being saved
        Assert.Equal([before[1]], before.Intersect(lessons.Select(lesson => lesson.GetProperty("id").GetGuid())));
        // the game in the middle of A left with it
        Assert.Empty((await scenario.Activities()).GetProperty("items").EnumerateArray());
    }

    [DockerFact]
    public async Task A_video_out_of_a_training_takes_the_games_it_had_in_the_middle_of_it()
    {
        await using var scenario = await BonusLessonScenario.StartEmptyAsync();
        var a = await scenario.SeedHouseVideoAsync("Vídeo A");
        var b = await scenario.SeedHouseVideoAsync("Vídeo B");
        var courseId = await scenario.CreateCourseAsync();
        var day = await scenario.HoldVideosAsync(courseId, null, a, b);
        await scenario.PlaceCheckpointAsync(a, courseId);
        await scenario.PlaceCheckpointAsync(b, courseId);

        await scenario.HoldVideosAsync(courseId, day, b);

        await using var scope = scenario.Factory.Services.CreateAsyncScope();
        Assert.Equal([b], await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().PlatformVideoCheckpoints
            .Where(stop => stop.CourseId == courseId).Select(stop => stop.VideoId).ToListAsync());
    }
}
