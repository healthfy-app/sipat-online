using System.Net;
using System.Text.Json;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Quality;

/// <summary>Who is behind the numbers of the dashboard of playback quality: the list a number opens adds up to the number.</summary>
public sealed class QualityViewersApiTests : QualityDashboardScene
{
    private static readonly (string List, string Trait)[] Charts =
    [
        ("byConnection", "connection"), ("byDevice", "device"), ("byQuality", "quality"), ("byDay", "day"), ("byDelivery", "delivery"), ("byHour", "hour"), ("videos", "video"),
    ];

    [DockerFact]
    public async Task The_people_of_every_number_add_up_to_it()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        var data = await Seed(factory);
        using var operation = await OperatorClient(factory);
        var quality = $"/api/platform/companies/{CompanyId:D}/playback-quality";
        var page = await Get(operation, $"{quality}?sipatId={data.SipatA}");

        foreach (var (list, trait) in Charts)
            foreach (var bar in page.GetProperty(list).EnumerateArray())
            {
                var (key, sessions) = Told(bar);
                var people = await Get(operation, $"{quality}/people?sipatId={data.SipatA}&by={trait}{(key is null ? "" : $"&of={key}")}");
                Assert.True(sessions == Sum(people, "sessions"), $"{trait} {key}: {sessions} on the page, {people}");
            }

        var everyone = await Get(operation, $"{quality}/people?sipatId={data.SipatA}&sort=sessions&descending=true");
        Assert.Equal((3, 4, 2, 1), (everyone.GetProperty("totalCount").GetInt32(), Sum(everyone, "sessions"), Sum(everyone, "stalled"), Sum(everyone, "neverStarted")));
        Assert.Equal("participant-p1", everyone.GetProperty("items")[0].GetProperty("login").GetString());

        var neverStarted = await Get(operation, $"{quality}/people?sipatId={data.SipatA}&trouble=neverStarted");
        Assert.Equal(data.P2, Assert.Single(neverStarted.GetProperty("items").EnumerateArray()).GetProperty("personId").GetGuid());
        var stalled = await Get(operation, $"{quality}/people?sipatId={data.SipatA}&trouble=stalled&sort=stalledTime&descending=true");
        Assert.Equal((2, data.P3), (stalled.GetProperty("totalCount").GetInt32(), stalled.GetProperty("items")[0].GetProperty("personId").GetGuid()));

        // a day, a name, and a training of another company
        Assert.Equal(2, Sum(await Get(operation, $"{quality}/people?sipatId={data.SipatA}&day=1"), "sessions"));
        Assert.Equal(1, (await Get(operation, $"{quality}/people?sipatId={data.SipatA}&search=participante%20p3")).GetProperty("totalCount").GetInt32());
        await Get(operation, $"{quality}/people?sipatId={data.SipatOfOtherCompany}", HttpStatusCode.NotFound);
    }

    /// <summary>What a bar of a chart is of, and how many sessions it says. An hour comes with its number, a video with its id.</summary>
    private static (string? Key, int Sessions) Told(JsonElement bar) =>
        bar.TryGetProperty("hour", out var hour) ? (hour.GetRawText(), bar.GetProperty("sessions").GetInt32())
            : (bar.TryGetProperty("key", out var key) ? key.GetString() : bar.GetProperty("videoId").GetString(), bar.GetProperty("indicators").GetProperty("sessions").GetInt32());

    private static int Sum(JsonElement people, string number) => people.GetProperty("items").EnumerateArray().Sum(person => person.GetProperty(number).GetInt32());
}
