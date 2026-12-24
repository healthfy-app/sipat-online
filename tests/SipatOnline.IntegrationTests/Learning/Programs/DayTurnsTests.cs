using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Programs;
using static SipatOnline.IntegrationTests.Support.CatalogCalls;

namespace SipatOnline.IntegrationTests.Learning.Programs;

/// <summary>
/// A day changes, or leaves, while people are in it: what each one does at that moment is kept for the game, or the video,
/// that their page showed, and never for what took its place.
/// </summary>
public sealed class DayTurnsTests
{
    [DockerFact]
    public async Task What_people_do_while_their_day_changes_is_of_what_their_page_showed()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await scenario.PersonAsync("ana");
        await scenario.PersonAsync("bia");
        var training = await scenario.TrainingAsync("SIPAT", days: 1);
        var editor = $"/api/admin/training-editor/courses/{await CourseOfAsync(scenario, training)}";
        Guid[] videos = [await AddVideoAsync(scenario), await AddVideoAsync(scenario), await AddVideoAsync(scenario)];
        Guid[] games = [await GameAsync(scenario, "Capacete"), await GameAsync(scenario, "Extintor")];
        await ShowAsync(scenario, training, videos);
        await PlayAsync(games[0], games[1]);
        await scenario.LaunchAsync(training);
        var (track, _) = await scenario.FirstLessonAsync(training);
        var day = $"/api/learning/tracks/{track}";
        using var ana = await scenario.SignInAsync("ana");
        using var bia = await scenario.SignInAsync("bia");

        // the two games trade places while Ana answers the first one of her page: it is the one she finished, wherever it is
        var (place, game) = await FirstGameAsync(ana, day);
        Assert.Equal(games[0], game);
        await PlayAsync(games[1], games[0]);
        await InLine.RunAsync(scenario.Factory, Held(track), () => AnswerAsync(ana, day, place, game), () => scenario.LaunchAsync(training));
        Assert.Equal([(games[1], null), (games[0], "completed")], await GamesAsync(ana, day));

        // and the change that comes before the answer leaves it on the same game too
        (place, game) = await FirstGameAsync(bia, day);
        Assert.Equal(games[1], game);
        await PlayAsync(games[0], games[1]);
        await InLine.RunAsync(scenario.Factory, Held(track), () => scenario.LaunchAsync(training), () => AnswerAsync(bia, day, place, game));
        Assert.Equal([(games[0], null), (games[1], "completed")], await GamesAsync(bia, day));
        Assert.Equal([(games[0], "completed"), (games[1], null)], await GamesAsync(ana, day));

        // a video leaves the day while Ana starts it: she keeps what she watched, out of the day
        var lessons = await LessonsAsync(ana, day);
        await ShowAsync(scenario, training, videos[1..]);
        await InLine.RunAsync(scenario.Factory, Held(track), () => StartAsync(ana, day, lessons[0]), () => scenario.LaunchAsync(training));
        Assert.Equal(lessons[1..], await LessonsAsync(ana, day));
        Assert.Equal(1, await QueryAsync(scenario, db => db.LearningProgress.CountAsync(row => row.LessonId == lessons[0])));

        // and one that already left is not started: the page is told that the day changed
        await ShowAsync(scenario, training, videos[2..]);
        JsonElement refused = default;
        await InLine.RunAsync(scenario.Factory, Held(track), () => scenario.LaunchAsync(training),
            async () => refused = await StartAsync(bia, day, lessons[1], HttpStatusCode.BadRequest));
        AssertRefused(refused, LearningErrors.RevisionMismatch.Code, LearningErrors.RevisionMismatch.Message);
        Assert.Equal(lessons[2..], await LessonsAsync(bia, day));

        Task PlayAsync(params Guid[] order) => scenario.Send(HttpMethod.Put, $"{editor}/modules",
            new { items = order.Select(moduleId => new { moduleId, afterVideoCount = videos.Length }) });
    }

    [DockerFact]
    public async Task A_training_is_not_deleted_under_who_is_starting_it()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await scenario.PersonAsync("ana");
        using var ana = await scenario.SignInAsync("ana");

        foreach (var startedFirst in new[] { true, false })
        {
            var training = await scenario.TrainingAsync(startedFirst ? "Começado antes" : "Excluído antes", days: 1);
            await scenario.LaunchAsync(training);
            var (track, lesson) = await scenario.FirstLessonAsync(training);
            Task<JsonElement> Start(HttpStatusCode expected) => StartAsync(ana, $"/api/learning/tracks/{track}", lesson, expected);
            Task<JsonElement> Delete(HttpStatusCode expected) =>
                scenario.Send(HttpMethod.Delete, $"/api/admin/sipats/{training}", new { }, expected);

            // whoever comes first is attended, and the other hears why not
            JsonElement refused = default;
            await InLine.RunAsync(scenario.Factory, Held(track), startedFirst
                ? [() => Start(HttpStatusCode.OK), async () => refused = await Delete(HttpStatusCode.Conflict)]
                : [() => Delete(HttpStatusCode.NoContent), async () => refused = await Start(HttpStatusCode.BadRequest)]);
            var (reason, left) = startedFirst ? (ProgramErrors.Started, 1) : (LearningErrors.RevisionMismatch, 0);
            AssertRefused(refused, reason.Code, reason.Message);
            Assert.Equal((left, left), (await scenario.DaysAsync("ana", training),
                await QueryAsync(scenario, db => db.LearningProgress.CountAsync(row => row.LessonId == lesson))));
        }
    }

    private static async Task<Guid> GameAsync(TrainingAudienceScenario scenario, string title) =>
        Id(await scenario.Send(HttpMethod.Post, "/api/admin/training-editor/modules", CoordinatorScenario.Quiz(title), HttpStatusCode.Created));

    /// <summary>The videos of its only day, with the games it had.</summary>
    private static async Task ShowAsync(TrainingAudienceScenario scenario, Guid training, Guid[] videoIds)
    {
        var plan = $"/api/admin/sipats/{training}/plan";
        var day = Assert.Single((await scenario.Get(plan)).EnumerateArray());
        await scenario.Send(HttpMethod.Put, plan, new
        {
            days = new[]
            {
                new
                {
                    id = Id(day),
                    title = day.GetProperty("title").GetString(),
                    date = day.GetProperty("date").GetString(),
                    videoIds,
                    gameIds = TrainingAudienceScenario.Ids(day, "gameIds")
                }
            }
        });
    }

    private static async Task<(string Place, Guid Game)> FirstGameAsync(HttpClient person, string day)
    {
        var first = (await Get(person, $"{day}/activities")).GetProperty("items")[0];
        return (first.GetProperty("id").GetString()!, Id(first.GetProperty("module")));
    }

    /// <summary>The games of the day, in order, with what the person made of each.</summary>
    private static async Task<(Guid Game, string? Outcome)[]> GamesAsync(HttpClient person, string day) =>
        (await Get(person, $"{day}/activities")).GetProperty("items").EnumerateArray()
            .Select(item => (Id(item.GetProperty("module")), item.GetProperty("outcome").GetString())).ToArray();

    private static async Task<Guid[]> LessonsAsync(HttpClient person, string day) =>
        (await Get(person, day)).GetProperty("lessons").EnumerateArray().Select(Id).ToArray();

    private static Task<JsonElement> AnswerAsync(HttpClient person, string day, string place, Guid gameId) =>
        TrainingAudienceScenario.SendAs(person, HttpMethod.Put, $"{day}/activities/{place}/outcome", new { outcome = "completed", score = 10, stars = 3, gameId });

    private static Task<JsonElement> StartAsync(HttpClient person, string day, Guid lesson, HttpStatusCode expected = HttpStatusCode.OK) =>
        TrainingAudienceScenario.SendAs(person, HttpMethod.Put, $"{day}/lessons/{lesson}/position", new { positionMilliseconds = 1000 }, expected);

    private static FormattableString Held(Guid track)
    {
        var turn = $"sipat.day:{track:D}";
        return $"SELECT pg_advisory_xact_lock(hashtextextended({turn}, 0))";
    }
}
