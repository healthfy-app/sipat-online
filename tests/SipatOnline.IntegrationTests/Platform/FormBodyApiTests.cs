using System.Net;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Games;
using static SipatOnline.IntegrationTests.Support.CatalogCalls;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>A picture or a video comes in a form: whatever else arrives is told what is missing, as an empty form is.</summary>
public sealed class FormBodyApiTests
{
    [DockerFact]
    public async Task A_body_that_is_no_form_is_told_what_is_missing()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        using var operation = await scenario.OperationAsync();
        var course = Id(await Send(operation, HttpMethod.Post, "courses", new { title = "Modelo" }, HttpStatusCode.Created));
        var video = await AddVideoAsync(scenario);
        async Task<string?> Told(HttpMethod method, string path) =>
            (await Send(operation, method, path, new { cover = "foto" }, HttpStatusCode.BadRequest)).GetProperty("title").GetString();

        Assert.Equal(CatalogErrors.CoverMissing.Code, await Told(HttpMethod.Put, $"courses/{course}/cover"));
        Assert.Equal(VideoErrors.FileRequired.Code, await Told(HttpMethod.Post, "videos"));
        Assert.Equal(VideoErrors.PictureSizeInvalid.Code, await Told(HttpMethod.Put, $"videos/{video}/thumbnail"));
        Assert.Equal(GameErrors.ImageSizeInvalid.Code, await Told(HttpMethod.Post, "game-images"));
    }
}
