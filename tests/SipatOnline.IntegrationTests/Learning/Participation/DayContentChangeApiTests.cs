using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Participation;

/// <summary>
/// The videos of a day change while a participant is in it: what was done is kept, and a training that is over is not
/// rewritten.
/// </summary>
public sealed class DayContentChangeApiTests
{
    [DockerFact]
    public async Task Extra_added_to_a_day_in_progress_keeps_progress()
    {
        await using var scenario = await BonusLessonScenario.StartEmptyAsync();
        var a = await scenario.SeedHouseVideoAsync("Vídeo A");
        var b = await scenario.SeedHouseVideoAsync("Vídeo B");
        var x = await scenario.CreateExternalAsync("Extra do YouTube", 0);
        await scenario.PlaceCheckpointAsync(b);
        await scenario.ApplyDayAsync(a, b);
        var before = await scenario.LessonIdsAsync();
        await scenario.CompleteAsync(before[0]);
        await scenario.AnswerAsync("checkpoint-1-0");
        var completedAt = (await scenario.Experience()).GetProperty("lessons")[0].GetProperty("completedAt").GetDateTimeOffset();

        var applied = await scenario.ApplyDayAsync(a, x, b);

        Assert.Equal(1, applied.GetProperty("updated").GetInt32());
        Assert.Equal(0, applied.GetProperty("kept").GetInt32());
        var lessons = (await scenario.Experience()).GetProperty("lessons").EnumerateArray().ToArray();
        Assert.Equal(["Vídeo A", "Extra do YouTube", "Vídeo B"], lessons.Select(item => item.GetProperty("title").GetString()));
        Assert.Equal([1, 2, 3], lessons.Select(item => item.GetProperty("position").GetInt32()));
        Assert.Equal([false, true, false], lessons.Select(item => item.GetProperty("isBonus").GetBoolean()));
        Assert.Equal(before[0], lessons[0].GetProperty("id").GetGuid());
        Assert.Equal(before[1], lessons[2].GetProperty("id").GetGuid());
        Assert.True(lessons[0].GetProperty("isCompleted").GetBoolean());
        Assert.Equal(completedAt, lessons[0].GetProperty("completedAt").GetDateTimeOffset());
        Assert.Equal(50, (await scenario.Experience()).GetProperty("track").GetProperty("progressPercentage").GetInt32());
        // the answer given on B's game stays on B, now the third lesson
        var game = Assert.Single((await scenario.Activities()).GetProperty("items").EnumerateArray(),
            item => item.GetProperty("lessonId").ValueKind == JsonValueKind.String);
        Assert.Equal(before[1], game.GetProperty("lessonId").GetGuid());
        Assert.Equal("checkpoint-2-0", game.GetProperty("id").GetString());
        Assert.Equal("completed", game.GetProperty("outcome").GetString());

        var again = await scenario.ApplyDayAsync(a, x, b);

        Assert.Equal(1, again.GetProperty("kept").GetInt32());
        Assert.Equal(lessons.Select(item => item.GetProperty("id").GetGuid()), await scenario.LessonIdsAsync());
        Assert.Equal("completed", Assert.Single((await scenario.Activities()).GetProperty("items").EnumerateArray()).GetProperty("outcome").GetString());
    }

    [DockerFact]
    public async Task Extra_removed_from_a_day_in_progress_keeps_progress()
    {
        await using var scenario = await BonusLessonScenario.StartEmptyAsync();
        var a = await scenario.SeedHouseVideoAsync("Vídeo A");
        var x = await scenario.CreateExternalAsync("Extra do YouTube", 0);
        var b = await scenario.SeedHouseVideoAsync("Vídeo B");
        await scenario.PlaceCheckpointAsync(b);
        await scenario.ApplyDayAsync(a, x, b);
        var before = await scenario.LessonIdsAsync();
        await scenario.CompleteAsync(before[0]);
        await scenario.AnswerAsync("checkpoint-2-0");
        var completedAt = (await scenario.Experience()).GetProperty("lessons")[0].GetProperty("completedAt").GetDateTimeOffset();

        var applied = await scenario.ApplyDayAsync(a, b);

        Assert.Equal(1, applied.GetProperty("updated").GetInt32());
        var lessons = (await scenario.Experience()).GetProperty("lessons").EnumerateArray().ToArray();
        Assert.Equal([before[0], before[2]], lessons.Select(item => item.GetProperty("id").GetGuid()));
        Assert.Equal([1, 2], lessons.Select(item => item.GetProperty("position").GetInt32()));
        Assert.Equal([false, false], lessons.Select(item => item.GetProperty("isBonus").GetBoolean()));
        Assert.Equal(completedAt, lessons[0].GetProperty("completedAt").GetDateTimeOffset());
        var game = Assert.Single((await scenario.Activities()).GetProperty("items").EnumerateArray());
        Assert.Equal(before[2], game.GetProperty("lessonId").GetGuid());
        Assert.Equal("checkpoint-1-0", game.GetProperty("id").GetString());
        Assert.Equal("completed", game.GetProperty("outcome").GetString());
    }

    [DockerFact]
    public async Task House_change_in_a_day_in_progress_keeps_what_was_done()
    {
        await using var scenario = await BonusLessonScenario.StartEmptyAsync();
        var a = await scenario.SeedHouseVideoAsync("Vídeo A");
        var b = await scenario.SeedHouseVideoAsync("Vídeo B");
        var c = await scenario.SeedHouseVideoAsync("Vídeo C");
        var x = await scenario.CreateExternalAsync("Extra do YouTube", 0);
        await scenario.PlaceCheckpointAsync(b);
        await scenario.ApplyDayAsync(a, b);
        var before = await scenario.LessonIdsAsync();
        await scenario.CompleteAsync(before[0]);
        await scenario.AnswerAsync("checkpoint-1-0");

        // a video and a game come in, before what was answered
        await scenario.PlaceCheckpointAsync(c);
        Assert.Equal(1, (await scenario.ApplyDayAsync(c, a, x, b)).GetProperty("updated").GetInt32());
        var lessons = (await scenario.Experience()).GetProperty("lessons").EnumerateArray().ToArray();
        Assert.Equal(["Vídeo C", "Vídeo A", "Extra do YouTube", "Vídeo B"], lessons.Select(item => item.GetProperty("title").GetString()));
        Assert.Equal([before[0], before[1]], new[] { lessons[1], lessons[3] }.Select(item => item.GetProperty("id").GetGuid()));
        Assert.True(lessons[1].GetProperty("isCompleted").GetBoolean());
        Assert.Equal(["checkpoint-0-0 ", "checkpoint-3-0 completed"], await OutcomesAsync());

        // the watched and answered videos leave, and come back with everything
        Assert.Equal(1, (await scenario.ApplyDayAsync(c)).GetProperty("updated").GetInt32());
        Assert.Single(await scenario.LessonIdsAsync());
        Assert.Equal(["checkpoint-0-0 "], await OutcomesAsync());
        Assert.Equal(1, (await scenario.ApplyDayAsync(a, b, c)).GetProperty("updated").GetInt32());
        lessons = (await scenario.Experience()).GetProperty("lessons").EnumerateArray().ToArray();
        Assert.Equal(before[0], lessons[0].GetProperty("id").GetGuid());
        Assert.True(lessons[0].GetProperty("isCompleted").GetBoolean());
        Assert.Equal(["checkpoint-1-0 completed", "checkpoint-2-0 "], await OutcomesAsync());
        Assert.Equal(1, (await scenario.ApplyDayAsync(a, b, c)).GetProperty("kept").GetInt32());

        async Task<string[]> OutcomesAsync() => (await scenario.Activities()).GetProperty("items").EnumerateArray()
            .Select(item => $"{item.GetProperty("id").GetString()} {item.GetProperty("outcome").GetString()}").ToArray();
    }

    [DockerFact]
    public async Task Day_in_progress_of_a_training_that_is_over_is_not_rewritten()
    {
        await using var scenario = await BonusLessonScenario.StartEmptyAsync();
        var a = await scenario.SeedHouseVideoAsync("Vídeo A");
        var b = await scenario.SeedHouseVideoAsync("Vídeo B");
        await scenario.ApplyDayAsync(a);
        await scenario.CompleteAsync((await scenario.LessonIdsAsync())[0]);
        await using (var scope = scenario.Factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().SipatEvents.Where(item => item.Id == scenario.SipatId)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(item => item.StartsAt, DateTimeOffset.UtcNow.AddDays(-3))
                    .SetProperty(item => item.EndsAt, DateTimeOffset.UtcNow.AddDays(-1)));

        Assert.Equal(1, (await scenario.ApplyDayAsync(a, b)).GetProperty("kept").GetInt32());
    }

    [DockerFact]
    public async Task Games_stay_beside_their_video_when_the_structure_changes()
    {
        await using var scenario = await BonusLessonScenario.StartEmptyAsync();
        var a = await scenario.SeedHouseVideoAsync("Vídeo A");
        var b = await scenario.SeedHouseVideoAsync("Vídeo B");
        var c = await scenario.SeedHouseVideoAsync("Vídeo C");
        var courseId = await scenario.CreateCourseAsync();
        var path = $"/api/platform/catalog/courses/{courseId}";
        var first = await SaveAsync((null, [a]), (null, [b]));
        var days = first.GetProperty("lessons").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToArray();
        var gameA = await scenario.CreateQuizAsync("Jogo do dia 1");
        var gameB = await scenario.CreateQuizAsync("Jogo do dia 2");
        await scenario.Call(scenario.Platform, $"{path}/modules", HttpMethod.Put, new
        {
            items = new[] { new { moduleId = gameA, afterVideoCount = 1 }, new { moduleId = gameB, afterVideoCount = 2 } }
        });

        Assert.Equal([(gameA, 2), (gameB, 3)], Places(await SaveAsync((days[0], [c, a]), (days[1], [b]))));
        // without its video the game stays on its day
        Assert.Equal([(gameA, 1), (gameB, 2)], Places(await SaveAsync((days[0], [c]), (days[1], [b]))));
        // a day left without videos keeps its game, which now opens it, also when a video comes back
        Assert.Equal([(gameA, 1, null), (gameB, 1, days[1])], Openings(await SaveAsync((days[0], [c]), (days[1], []))));
        Assert.Equal([(gameA, 1, null), (gameB, 1, days[1])], Openings(await SaveAsync((days[0], [c]), (days[1], [b]))));
        // the days trade places, and each game goes with its own; a game leaves the training only with its day
        Assert.Equal([(gameB, 0, null), (gameA, 2, null)], Openings(await SaveAsync((days[1], [b]), (days[0], [c]))));
        Assert.Equal([(gameA, 1, null)], Openings(await SaveAsync((days[0], [c]))));

        Task<JsonElement> SaveAsync(params (Guid? Id, Guid[] Videos)[] lessons) =>
            scenario.Call(scenario.Platform, $"{path}/structure", HttpMethod.Put, new
            {
                lessons = lessons.Select((day, index) => new
                {
                    id = day.Id,
                    title = $"Dia {index + 1}",
                    description = (string?)null,
                    videos = day.Videos.Select(video => new { videoId = video, title = (string?)null })
                })
            });

        static (Guid, int)[] Places(JsonElement course) => [.. Openings(course).Select(game => (game.Game, game.After))];

        // by place: the list comes in the order the games were put in
        static (Guid Game, int After, Guid? Opens)[] Openings(JsonElement course) => [.. course.GetProperty("modules").EnumerateArray()
            .Select(item => (Game: item.GetProperty("moduleId").GetGuid(), After: item.GetProperty("afterVideoCount").GetInt32(),
                Opens: item.GetProperty("opensLessonId") is { ValueKind: JsonValueKind.String } opens ? opens.GetGuid() : (Guid?)null))
            .OrderBy(game => game.After)];
    }
}
