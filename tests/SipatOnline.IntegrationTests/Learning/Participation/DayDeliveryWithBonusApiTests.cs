using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Participation;

/// <summary>
/// How a day with extra videos is delivered, answered and taken back.
/// </summary>
public sealed class DayDeliveryWithBonusApiTests
{
    [DockerFact]
    public async Task Answer_from_a_page_opened_before_an_extra_moved_the_videos_is_refused()
    {
        await using var scenario = await BonusLessonScenario.StartEmptyAsync();
        var a = await scenario.SeedHouseVideoAsync("Vídeo A");
        var b = await scenario.SeedHouseVideoAsync("Vídeo B");
        var x = await scenario.CreateExternalAsync("Extra do YouTube", 0);
        await scenario.PlaceCheckpointAsync(a);
        await scenario.PlaceCheckpointAsync(b);
        await scenario.ApplyDayAsync(a, b);
        var before = await scenario.LessonIdsAsync();
        await scenario.CompleteAsync(before[0]);
        Assert.Equal(1, (await scenario.ApplyDayAsync(x, a, b)).GetProperty("updated").GetInt32());

        // B's game was checkpoint-1-0 on the old page; that id now names A's game
        var stale = await scenario.AnswerAsync("checkpoint-1-0", before[1], HttpStatusCode.Conflict);

        Assert.Equal("learning.activity.stale", stale.GetProperty("code").GetString());
        Assert.Equal("A lista de atividades mudou. Atualize a página.", stale.GetProperty("detail").GetString());
        Assert.Equal(new string?[] { null, null }, await OutcomesAsync());

        await scenario.AnswerAsync("checkpoint-2-0", before[1]);
        Assert.Equal(new string?[] { null, "completed" }, await OutcomesAsync());

        // a page that does not say which video it shows is answered as before
        await scenario.AnswerAsync("checkpoint-1-0");
        Assert.Equal(new string?[] { "completed", "completed" }, await OutcomesAsync());

        async Task<string?[]> OutcomesAsync()
        {
            var items = (await scenario.Activities()).GetProperty("items").EnumerateArray().ToArray();
            Assert.Equal([before[0], before[1]], items.Select(item => item.GetProperty("lessonId").GetGuid()));
            return items.Select(item => item.GetProperty("outcome").GetString()).ToArray();
        }
    }

    [DockerFact]
    public async Task Failing_day_takes_back_the_whole_application()
    {
        await using var scenario = await BonusLessonScenario.StartEmptyAsync();
        var a = await scenario.SeedHouseVideoAsync("Vídeo A");
        var b = await scenario.SeedHouseVideoAsync("Vídeo B");
        var x = await scenario.CreateExternalAsync("Extra do YouTube", 0);
        // a house video without a duration cannot become a lesson, so its day fails after the day before it was saved
        var broken = await scenario.SeedHouseVideoAsync("Vídeo sem duração", 0);

        var refusedFirst = await scenario.ApplyDaysAsync("Dia 1", [a, b], [broken], HttpStatusCode.BadRequest);

        Assert.Equal("learning.lesson.duration_invalid", refusedFirst.GetProperty("code").GetString());
        Assert.Equal((0, 0), await CountAsync());

        await scenario.ApplyDayAsync(a, b);
        var before = await scenario.LessonIdsAsync();
        await scenario.CompleteAsync(before[0]);
        Assert.Equal((1, 1), await CountAsync());

        var refusedMerge = await scenario.ApplyDaysAsync("Dia 1 renomeado", [a, x, b], [broken], HttpStatusCode.BadRequest);

        Assert.Equal("learning.lesson.duration_invalid", refusedMerge.GetProperty("code").GetString());
        Assert.Equal((1, 1), await CountAsync());
        Assert.Equal(before, await scenario.LessonIdsAsync());
        var experience = await scenario.Experience();
        Assert.Equal("Dia 1", experience.GetProperty("track").GetProperty("dayTitle").GetString());
        Assert.True(experience.GetProperty("lessons")[0].GetProperty("isCompleted").GetBoolean());

        async Task<(int Tracks, int Audits)> CountAsync()
        {
            await using var scope = scenario.Factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            return (await db.LearningTracks.CountAsync(item => item.SipatEventId == scenario.SipatId),
                await db.AuditEntries.CountAsync(item => item.Action == "learning.sipat.launched"));
        }
    }

    [DockerFact]
    public async Task End_game_after_a_trailing_extra_is_due_after_the_last_house_video()
    {
        await using var scenario = await BonusLessonScenario.StartWithTrailingExtraAsync();

        var lessons = (await scenario.Experience()).GetProperty("lessons").EnumerateArray().ToArray();
        Assert.Equal([false, true], lessons.Select(item => item.GetProperty("isBonus").GetBoolean()));
        Assert.Equal(0, lessons[1].GetProperty("durationMilliseconds").GetInt64());
        var activities = await scenario.Participant.GetFromJsonAsync<JsonElement>($"/api/learning/tracks/{scenario.TrackId}/activities");

        var activity = Assert.Single(activities.GetProperty("items").EnumerateArray());
        Assert.Equal(1, activity.GetProperty("afterVideoCount").GetInt32());
    }

    [DockerFact]
    public async Task Day_of_only_extras_is_not_delivered()
    {
        await using var scenario = await BonusLessonScenario.StartEmptyAsync();
        var extra = await scenario.CreateExternalAsync("Extra do YouTube", 0);

        var refused = await scenario.ApplyDaysAsync("Dia 1", [extra], null, HttpStatusCode.BadRequest);

        Assert.Equal("learning.program_day_empty", refused.GetProperty("code").GetString());
        Assert.Empty(await LaunchedTraining.TracksAsync(scenario.Factory.Services, scenario.SipatId));
    }
}
