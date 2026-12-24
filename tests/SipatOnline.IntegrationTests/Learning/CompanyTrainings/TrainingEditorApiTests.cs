using System.Net;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.CompanyTrainings;

// inside the namespace, so that its Catalog constant wins over the Learning.Catalog namespace
using static SipatOnline.IntegrationTests.Support.CatalogCalls;

/// <summary>The editor of a company's training: what it changes there, and what it refuses because it is of others.</summary>
public sealed class TrainingEditorApiTests
{
    private const string Editor = "/api/admin/training-editor";

    [DockerFact]
    public async Task The_games_are_the_companys_or_used_as_they_are()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await using var other = await scenario.OtherCompanyAsync("outra", "Outra");
        using var operation = await scenario.OperationAsync();
        var at = $"{Editor}/courses/{await CourseOfAsync(scenario, await scenario.TrainingAsync("Altura", 1))}";
        var operations = Id(await Send(operation, HttpMethod.Post, "modules", CoordinatorScenario.Quiz("Da operação"), HttpStatusCode.Created));
        var others = Id(await other.Send(HttpMethod.Post, $"{Editor}/modules", CoordinatorScenario.Quiz("Da outra"), HttpStatusCode.Created));
        var own = Id(await scenario.Send(HttpMethod.Post, $"{Editor}/modules", CoordinatorScenario.Quiz("Da empresa"), HttpStatusCode.Created));

        // its own is changed; the operation's is not; another company's does not exist for it
        await scenario.Send(HttpMethod.Put, $"{Editor}/modules/{own}", CoordinatorScenario.Quiz("Da empresa, de novo"));
        foreach (var method in new[] { HttpMethod.Put, HttpMethod.Delete })
        {
            AssertRefused(await scenario.Send(method, $"{Editor}/modules/{operations}", CoordinatorScenario.Quiz("Trocado"), HttpStatusCode.Forbidden),
                "learning.game_module.not_yours", "Este jogo é da operação. Duplique-o para ter uma cópia sua e alterá-la.");
            foreach (var gone in new[] { others, Guid.NewGuid() })
                AssertNoGame(await scenario.Send(method, $"{Editor}/modules/{gone}", CoordinatorScenario.Quiz("Trocado"), HttpStatusCode.NotFound));
        }

        // a copy of the operation's is the company's
        var copy = await scenario.Send(HttpMethod.Post, $"{Editor}/modules/{operations}/duplicate", new { }, HttpStatusCode.Created);
        Assert.Equal(("Da operação (cópia)", scenario.TenantId), (copy.GetProperty("title").GetString(), copy.GetProperty("tenantId").GetGuid()));
        AssertNoGame(await scenario.Send(HttpMethod.Post, $"{Editor}/modules/{others}/duplicate", new { }, HttpStatusCode.NotFound));
        Assert.Equal(Sorted(operations, own, Id(copy)), Sorted((await scenario.Get($"{Editor}/modules")).EnumerateArray().Select(Id).ToArray()));

        // what it places in its training is of the operation or its own
        object Placed(params Guid[] games) => new { items = games.Select(game => new { moduleId = game, afterVideoCount = 1 }).ToArray() };
        AssertNoGame(await scenario.Send(HttpMethod.Put, $"{at}/modules", Placed(own, others), HttpStatusCode.NotFound));
        var placed = await scenario.Send(HttpMethod.Put, $"{at}/modules", Placed(own, operations));
        Assert.Equal([own, operations], placed.GetProperty("modules").EnumerateArray().Select(item => item.GetProperty("moduleId").GetGuid()));
        var video = Id(placed.GetProperty("videos")[0]);
        object InTheMiddle(Guid game) => new { items = new[] { new { timeMilliseconds = 1000, moduleId = game } } };
        AssertNoGame(await scenario.Send(HttpMethod.Put, $"{at}/videos/{video}/checkpoints", InTheMiddle(others), HttpStatusCode.NotFound));
        Assert.Equal(1, (await scenario.Send(HttpMethod.Put, $"{at}/videos/{video}/checkpoints", InTheMiddle(own))).GetProperty("checkpoints").GetArrayLength());

        // the picture of a game: kept for good at its address, for whoever plays
        const string images = $"{Editor}/game-images";
        AssertRefused(await SendFile(scenario.Admin, HttpMethod.Post, images, "foto", [1], HttpStatusCode.BadRequest), "game.image_size_invalid", "Escolha uma imagem de até 2 MB.");
        AssertRefused(await SendFile(scenario.Admin, HttpMethod.Post, images, "image", [1], HttpStatusCode.BadRequest), "game.image_content_invalid", "Envie uma imagem PNG, JPEG ou WebP.");
        foreach (var (client, address) in new[] { (scenario.Admin, images), (operation, $"{Catalog}/game-images") })
        {
            var image = (await SendFile(client, HttpMethod.Post, address, "image", PngPicture.Noise(20, 20))).GetProperty("imageUrl").GetString()!;
            using var shown = await other.Admin.GetAsync(image);
            Assert.Equal((HttpStatusCode.OK, "nosniff"), (shown.StatusCode, Assert.Single(shown.Headers.GetValues("X-Content-Type-Options"))));
            Assert.True(shown.Headers.CacheControl is { Private: true, MaxAge.TotalDays: 365 });
        }

        Assert.Equal(HttpStatusCode.NotFound, await StatusOf(other.Admin, $"/api/game-images/{Guid.NewGuid()}"));
    }

    [DockerFact]
    public async Task The_training_is_changed_by_its_company_alone()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await using var other = await scenario.OtherCompanyAsync("outra", "Outra");
        var sipat = await scenario.TrainingAsync("Altura", 1);
        var course = await CourseOfAsync(scenario, sipat);
        var at = $"{Editor}/courses/{course}";

        // whoever is of another company does not know it is there
        foreach (var path in new[] { at, $"{Editor}/sipats/{sipat}" })
        {
            Assert.Equal("Altura", (await scenario.Get(path)).GetProperty("sipatTitle").GetString());
            Assert.Equal(HttpStatusCode.NotFound, await StatusOf(other.Admin, path));
        }

        AssertRefused(await other.Send(HttpMethod.Put, at, new { title = "Tomado" }, HttpStatusCode.NotFound), "sipat.not_found", "O treinamento não foi encontrado.");
        Assert.Equal(HttpStatusCode.NotFound, await StatusOf(scenario.Admin, $"{Editor}/courses/{Guid.NewGuid()}"));
        Assert.Equal(HttpStatusCode.NotFound, await StatusOf(scenario.Admin, $"{Editor}/sipats/{Guid.NewGuid()}"));

        // one name, of the training and of its content; whether it is published and its game setting are not the editor's
        var before = (await scenario.Get(at)).GetProperty("course");
        var renamed = await scenario.Send(HttpMethod.Put, at,
            new { title = " Altura segura ", description = "Trabalho em altura.", status = "Nenhum", gamificationEnabled = true, gameType = "Memory" });
        Assert.Equal(("Altura segura", "Trabalho em altura."), (renamed.GetProperty("title").GetString(), renamed.GetProperty("description").GetString()));
        foreach (var kept in new[] { "status", "gamificationEnabled", "gameType" })
            Assert.Equal(before.GetProperty(kept).ToString(), renamed.GetProperty(kept).ToString());
        Assert.Equal("Altura segura", (await scenario.Get(at)).GetProperty("sipatTitle").GetString());

        // its videos: the ones the company uses, never one another company sent
        var video = Id(before.GetProperty("videos")[0]);
        object Lessons(Guid id) => new { lessons = new[] { new { title = "Dia 1", videos = new[] { new { videoId = id } } } } };
        AssertRefused(await scenario.Send(HttpMethod.Put, $"{at}/structure", Lessons(await AddVideoAsync(scenario, other.TenantId)), HttpStatusCode.BadRequest),
            "sipat.subject_not_allowed", "Um dos vídeos não está disponível para a sua empresa.");
        Assert.Equal([video], (await scenario.Send(HttpMethod.Put, $"{at}/structure", Lessons(video))).GetProperty("videos").EnumerateArray().Select(Id));

        // its cover, which the catalog of another company does not hand over
        AssertRefused(await SendFile(scenario.Admin, HttpMethod.Put, $"{at}/cover", "foto", [1], HttpStatusCode.BadRequest),
            "learning.platform_course.cover_missing", "Selecione uma foto para o treinamento.");
        AssertRefused(await SendFile(scenario.Admin, HttpMethod.Put, $"{at}/cover", "cover", [1], HttpStatusCode.BadRequest),
            "learning.platform_course.cover_content_invalid", "Envie um arquivo PNG, JPEG ou WebP com formato compatível.");
        var pictured = await SendFile(scenario.Admin, HttpMethod.Put, $"{at}/cover", "cover", PngPicture.Noise(20, 20));
        Assert.StartsWith($"{Catalog}/courses/{course:D}/cover?v=", pictured.GetProperty("coverUrl").GetString(), StringComparison.Ordinal);
        var ofCatalog = $"/api/admin/sipat-catalog/courses/{course}/cover";
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (await StatusOf(scenario.Admin, $"{at}/cover"), await StatusOf(scenario.Admin, ofCatalog)));
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (await StatusOf(other.Admin, $"{at}/cover"), await StatusOf(other.Admin, ofCatalog)));
        await scenario.Send(HttpMethod.Delete, $"{at}/cover", new { });
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (await StatusOf(scenario.Admin, $"{at}/cover"), await StatusOf(scenario.Admin, ofCatalog)));
    }

    private static void AssertNoGame(System.Text.Json.JsonElement answer) =>
        AssertRefused(answer, "learning.game_module.not_found", "O jogo não foi encontrado.");
}
