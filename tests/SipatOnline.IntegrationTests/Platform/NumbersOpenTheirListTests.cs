using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>A number of the screens of a company opens who it counts: the same ones, and of that company alone.</summary>
public sealed class NumbersOpenTheirListTests
{
    [DockerFact]
    public async Task The_people_of_a_unit_and_the_ones_a_training_goes_to()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var (plant, _, _) = await PeopleAsync(scenario);
        await using var other = await scenario.OtherCompanyAsync("outra", "Outra Empresa");

        Assert.Equal(["ana", "beto"], Logins(await scenario.Get($"/api/admin/registry/people?unitId={plant}&sort=name")));
        Assert.Equal(["beto"], Logins(await scenario.Get($"/api/admin/registry/people?unitId={plant}&search=BETO")));
        Assert.Empty(Logins(await other.Get($"/api/admin/registry/people?unitId={plant}")));

        var targets = new { targets = TrainingAudienceScenario.Targets([(plant, null)]) };
        var counted = await scenario.CountAsync((plant, null));
        var going = await scenario.Send(HttpMethod.Post, "/api/admin/registry/audience-people?sort=name", targets);
        Assert.Equal(counted.GetProperty("receiving").GetInt32(), Total(going));
        Assert.Equal(["ana", "beto"], Logins(going));
        Assert.Equal(counted.GetProperty("leftOutUnplaced").GetInt32(), Total(await scenario.Send(HttpMethod.Post, "/api/admin/registry/audience-people?leftOut=true", targets)));
    }

    [DockerFact]
    public async Task The_urn_of_a_draw_before_and_after_it_starts()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var (plant, office, training) = await PeopleAsync(scenario);
        await using (var scope = scenario.Factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().Tenants.Where(company => company.Id == scenario.TenantId)
                .ExecuteUpdateAsync(set => set.SetProperty(company => company.DrawEnabled, true));

        var ahead = $"/api/admin/draws/preview/urn?sipatEventId={training}&rule=Everyone&chances=One";
        Assert.Equal(2, Total(await scenario.Get($"{ahead}&unitIds={plant}")));
        Assert.Equal(0, Total(await scenario.Get($"{ahead}&unitIds={office}")));
        Assert.Equal(1, Total(await scenario.Get($"{ahead}&search=ana")));

        var draw = await scenario.Send(HttpMethod.Post, "/api/admin/draws",
            new { sipatEventId = training, mode = "Company", rule = "Everyone", chances = "One", prizes = 1 }, HttpStatusCode.Created);
        var urn = $"/api/admin/draws/{draw.GetProperty("id").GetGuid()}/urn";
        foreach (var column in new[] { "name", "unit", "daysDone", "chances" })
            Assert.Equal(draw.GetProperty("people").GetInt32(), Total(await scenario.Get($"{urn}?sort={column}&descending=true")));
        Assert.Equal(2, Total(await scenario.Get($"{urn}?round=0")));
    }

    [DockerFact]
    public async Task The_likes_the_ones_who_gave_them_and_the_comments()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var (_, _, training) = await PeopleAsync(scenario);
        await using var other = await scenario.OtherCompanyAsync("outra", "Outra Empresa");
        var (track, lesson) = await scenario.FirstLessonAsync(training);
        var video = $"/api/learning/tracks/{track}/lessons/{lesson}";
        using var ana = await scenario.SignInAsync("ana");
        using var beto = await scenario.SignInAsync("beto");
        foreach (var person in new[] { ana, beto })
            await TrainingAudienceScenario.SendAs(person, HttpMethod.Put, $"{video}/like", new { liked = true });
        await TrainingAudienceScenario.SendAs(ana, HttpMethod.Put, $"{video}/like/comment", new { text = "Muito bom" });
        using var operation = await scenario.OperationAsync();

        var report = await scenario.Get("/api/admin/video-likes?days=30");
        var reference = Uri.EscapeDataString(report.GetProperty("rows")[0].GetProperty("reference").GetString()!);
        Assert.Equal((2, 2, 1), (report.GetProperty("likes").GetInt32(), report.GetProperty("people").GetInt32(), report.GetProperty("feedbacks").GetInt32()));
        foreach (var (client, door) in new[] { (scenario.Admin, "/api/admin"), (operation, "/api/platform") })
        {
            Assert.Equal(["ana", "beto"], Logins(await CatalogCalls.Get(client, $"{door}/video-likes/people?days=30&sort=name")));
            Assert.Equal(2, Total(await CatalogCalls.Get(client, $"{door}/video-likes/given?days=30&reference={reference}")));
            Assert.Equal(["ana"], Logins(await CatalogCalls.Get(client, $"{door}/video-likes/given?withWords=true")));
            Total(await CatalogCalls.Get(client, $"{door}/video-likes/watchers?reference={reference}"));
            Assert.Equal(report.GetProperty("comments").GetInt32() + report.GetProperty("replies").GetInt32(), Total(await CatalogCalls.Get(client, $"{door}/video-likes/comments?days=30")));
            Assert.Equal(0, Total(await CatalogCalls.Get(client, $"{door}/video-likes/comments?liked=true")));
        }

        // whatever company it asks for, a company only hears of its own
        Assert.Equal(0, Total(await other.Get($"/api/admin/video-likes/people?companyId={scenario.TenantId}")));
        Assert.Equal(0, Total(await other.Get($"/api/admin/video-likes/given?companyId={scenario.TenantId}")));
    }

    /// <summary>Ana and Beto in the plant, which has the training; Carla in the office.</summary>
    private static async Task<(Guid Plant, Guid Office, Guid Training)> PeopleAsync(TrainingAudienceScenario scenario)
    {
        var (plant, office) = (await scenario.UnitAsync("Fábrica"), await scenario.UnitAsync("Escritório"));
        await scenario.PersonAsync("ana", plant);
        await scenario.PersonAsync("beto", plant);
        await scenario.PersonAsync("carla", office);
        var training = await scenario.TrainingAsync("SIPAT", 1, (plant, null));
        await scenario.LaunchAsync(training);
        return (plant, office, training);
    }

    private static int Total(JsonElement page) => page.GetProperty("totalCount").GetInt32();

    private static string[] Logins(JsonElement page) => [.. page.GetProperty("items").EnumerateArray().Select(person => person.GetProperty("login").GetString()!)];
}
