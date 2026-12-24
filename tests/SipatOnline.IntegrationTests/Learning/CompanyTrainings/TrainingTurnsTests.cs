using System.Net;
using SipatOnline.IntegrationTests.Support;
using static SipatOnline.IntegrationTests.Support.CatalogCalls;

namespace SipatOnline.IntegrationTests.Learning.CompanyTrainings;

/// <summary>
/// Two people change the same training at the same moment: one goes after the other, the database refuses neither, and what
/// is left is what both asked for, whoever came first.
/// </summary>
public sealed class TrainingTurnsTests
{
    [DockerFact]
    public async Task Who_it_is_for_its_launch_and_its_end_wait_for_each_other()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var head = await scenario.UnitAsync("Matriz");
        await scenario.PersonAsync("ana", head);
        await scenario.PersonAsync("bia", await scenario.UnitAsync("Filial"));

        foreach (var audienceFirst in new[] { true, false })
        {
            // for the whole company until one of the two makes it of a unit, while the other puts it out
            var training = await scenario.TrainingAsync(audienceFirst ? "Público antes" : "Público depois", days: 1);
            Task Audience() => scenario.AudienceAsync(training, [(head, null)]);
            Task Launch() => scenario.LaunchAsync(training);
            await InLine.RunAsync(scenario.Factory, Held(training), audienceFirst ? [Audience, Launch] : [Launch, Audience]);
            Assert.Equal((1, 0), (await scenario.DaysAsync("ana", training), await scenario.DaysAsync("bia", training)));

            // and deleted by both, it goes once: the second is told that it is not there any more
            Task Delete(HttpStatusCode expected) => scenario.Send(HttpMethod.Delete, $"/api/admin/sipats/{training}", new { }, expected);
            await InLine.RunAsync(scenario.Factory, Held(training), () => Delete(HttpStatusCode.NoContent), () => Delete(HttpStatusCode.NotFound));
            Assert.Equal(0, await scenario.DaysAsync("ana", training));
        }
    }

    [DockerFact]
    public async Task Its_days_and_the_editor_wait_for_each_other()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var training = await scenario.TrainingAsync("SIPAT", days: 2);
        var at = $"/api/admin/training-editor/courses/{await CourseOfAsync(scenario, training)}";
        var game = Id(await scenario.Send(HttpMethod.Post, "/api/admin/training-editor/modules", CoordinatorScenario.Quiz("Capacete"), HttpStatusCode.Created));
        var (first, second, third) = (await AddVideoAsync(scenario), await AddVideoAsync(scenario), await AddVideoAsync(scenario));
        Task Days(params Guid[] videos) => scenario.Send(HttpMethod.Put, $"/api/admin/sipats/{training}/plan", new
        {
            days = videos.Select((video, index) => new
            {
                title = $"Dia {index + 1}",
                date = DateTime.UtcNow.Date.AddDays(index).ToString("yyyy-MM-dd"),
                videoIds = new[] { video },
                gameIds = Array.Empty<Guid>()
            })
        });
        Task Lessons(Guid video) =>
            scenario.Send(HttpMethod.Put, $"{at}/structure", new { lessons = new[] { new { title = "Dia 1", videos = new[] { new { videoId = video } } } } });
        Task Games() => scenario.Send(HttpMethod.Put, $"{at}/modules", new { items = new[] { new { moduleId = game, afterVideoCount = 1 } } });
        Task Cover() => SendFile(scenario.Admin, HttpMethod.Put, $"{at}/cover", "cover", PngPicture.Noise(20, 20));

        // the board replaces the days while the editor replaces the videos, places a game and gives a picture
        await InLine.RunAsync(scenario.Factory, Held(training), () => Days(first, second), () => Lessons(third), Games, Cover);
        var course = (await scenario.Get(at)).GetProperty("course");
        Assert.Equal([third], course.GetProperty("videos").EnumerateArray().Select(Id));
        Assert.Equal([game], course.GetProperty("modules").EnumerateArray().Select(item => item.GetProperty("moduleId").GetGuid()));
        var picture = course.GetProperty("coverUrl").GetString();
        Assert.NotNull(picture);

        // and the other way round: the days are the ones of who came last, with the picture that nobody changed
        await InLine.RunAsync(scenario.Factory, Held(training), () => Lessons(first), () => Days(second, third));
        var plan = await scenario.Get($"/api/admin/sipats/{training}/plan");
        Assert.Equal([second, third], plan.EnumerateArray().Select(day => Assert.Single(TrainingAudienceScenario.Ids(day, "videoIds"))));
        Assert.Equal(picture, (await scenario.Get(at)).GetProperty("course").GetProperty("coverUrl").GetString());
    }

    private static FormattableString Held(Guid training) => $"""SELECT 1 FROM sipats."SipatEvents" WHERE "Id" = {training} FOR NO KEY UPDATE""";
}
