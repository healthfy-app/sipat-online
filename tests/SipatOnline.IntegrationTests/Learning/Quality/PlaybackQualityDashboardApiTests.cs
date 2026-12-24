using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Quality;

/// <summary>
/// The indicators of one company in the dashboard of playback quality, by day and training, for the operation only.
/// </summary>
public sealed class PlaybackQualityDashboardApiTests : QualityDashboardScene
{
    [DockerFact]
    public async Task Aggregates_the_company_indicators_in_the_database()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        var data = await Seed(factory);
        using var operatorClient = await OperatorClient(factory);

        var body = await Get(operatorClient, $"/api/platform/companies/{CompanyId:D}/playback-quality?sipatId={data.SipatA}");

        var indicators = body.GetProperty("indicators");
        Assert.Equal(4, indicators.GetProperty("sessions").GetInt32());
        Assert.Equal(3, indicators.GetProperty("startedSessions").GetInt32());
        Assert.Equal(25, indicators.GetProperty("neverStartedPercent").GetProperty("value").GetDouble(), 6);
        Assert.Equal("Poor", indicators.GetProperty("stalledSessionsPercent").GetProperty("level").GetString());
        Assert.Equal(2000, indicators.GetProperty("averageStartupMilliseconds").GetProperty("value").GetDouble(), 6);

        var byHour = body.GetProperty("byHour");
        Assert.Equal(24, byHour.GetArrayLength());
        Assert.Equal(2, byHour[10].GetProperty("sessions").GetInt32());
        Assert.Equal(1, byHour[10].GetProperty("stalledSessions").GetInt32());
        Assert.Equal(2, byHour[17].GetProperty("sessions").GetInt32());
        Assert.Equal(1, byHour[17].GetProperty("stalledSessions").GetInt32());

        var device = Buckets(body, "byDevice");
        Assert.Equal(2, device.Count);
        Assert.Equal(3, device["phone"]);
        Assert.Equal(1, device["desktop"]);

        var connection = Buckets(body, "byConnection");
        Assert.Equal(3, connection.Count);
        Assert.Equal(1, connection["unknown"]);
        Assert.Equal(2, connection["3g"]);
        Assert.Equal(1, connection["4g"]);

        var quality = Buckets(body, "byQuality");
        Assert.Equal(3, quality.Count);
        Assert.True(quality.ContainsKey("single") && quality.ContainsKey("720p") && quality.ContainsKey("480p"));

        var day = Buckets(body, "byDay");
        Assert.Equal(2, day["1"]);
        Assert.Equal(1, day["2"]);
        Assert.Equal(1, day[""]);

        Assert.Equal([1, 2], body.GetProperty("days").EnumerateArray().Select(item => item.GetInt32()).ToArray());

        var people = body.GetProperty("people").EnumerateArray().Select(item => item.GetProperty("participantId").GetGuid()).ToArray();
        Assert.Equal([data.P2, data.P3], people);
        Assert.Equal("participant-p2", body.GetProperty("people")[0].GetProperty("loginIdentifier").GetString());

        var video = Assert.Single(body.GetProperty("videos").EnumerateArray());
        Assert.Equal("Vídeo de teste", video.GetProperty("title").GetString());
        Assert.Equal(3, video.GetProperty("indicators").GetProperty("sessions").GetInt32());

        // which way the videos came: straight from the storage, through the API, or not told (before it was measured)
        var delivery = Buckets(body, "byDelivery");
        Assert.Equal(3, delivery.Count);
        Assert.Equal(2, delivery["storage"]);
        Assert.Equal(1, delivery["server"]);
        Assert.Equal(1, delivery[""]);
        // and how each way went: the one through the API is the playback that stalled 15 s
        var throughServer = body.GetProperty("byDelivery").EnumerateArray()
            .Single(item => item.GetProperty("key").GetString() == "server").GetProperty("indicators");
        Assert.Equal(100, throughServer.GetProperty("stalledSessionsPercent").GetProperty("value").GetDouble(), 6);
        Assert.Equal(2000, throughServer.GetProperty("averageStartupMilliseconds").GetProperty("value").GetDouble(), 6);
    }

    [DockerFact]
    public async Task Filters_by_day()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        var data = await Seed(factory);
        using var operatorClient = await OperatorClient(factory);

        var body = await Get(operatorClient, $"/api/platform/companies/{CompanyId:D}/playback-quality?sipatId={data.SipatA}&day=1");

        Assert.Equal(2, body.GetProperty("indicators").GetProperty("sessions").GetInt32());
        Assert.Equal(1, body.GetProperty("day").GetInt32());
        var byHour = body.GetProperty("byHour");
        Assert.Equal(2, byHour[10].GetProperty("sessions").GetInt32());
        Assert.Equal(0, byHour[17].GetProperty("sessions").GetInt32());
    }

    [DockerFact]
    public async Task Opens_on_the_latest_sipat_with_sessions()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        var data = await Seed(factory);
        using var operatorClient = await OperatorClient(factory);

        var body = await Get(operatorClient, $"/api/platform/companies/{CompanyId:D}/playback-quality");

        Assert.Equal(data.SipatA, body.GetProperty("sipatId").GetGuid());
        var sipats = body.GetProperty("sipats").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToArray();
        Assert.Equal([data.SipatB, data.SipatA, data.SipatC], sipats);
    }

    [DockerFact]
    public async Task Refuses_a_sipat_of_another_company()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        var data = await Seed(factory);
        using var operatorClient = await OperatorClient(factory);

        var refused = await Get(operatorClient,
            $"/api/platform/companies/{CompanyId:D}/playback-quality?sipatId={data.SipatOfOtherCompany}", HttpStatusCode.NotFound);
        Assert.Equal("learning.playback_quality.sipat_not_found", refused.GetProperty("code").GetString());

        var unknownCompany = await Get(operatorClient,
            $"/api/platform/companies/{Guid.NewGuid():D}/playback-quality", HttpStatusCode.NotFound);
        Assert.Equal("learning.playback_quality.company_not_found", unknownCompany.GetProperty("code").GetString());
    }

    [DockerFact]
    public async Task Refuses_company_administrators()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        await Seed(factory);
        using var admin = Client(factory, "integration-test.localhost");
        await Login(admin, "admin-root", "AdminPassword123");

        using var company = await admin.GetAsync($"/api/platform/companies/{CompanyId:D}/playback-quality");
        using var comparison = await admin.GetAsync("/api/platform/playback-quality");

        // the company host does not serve /api/platform at all (tenant middleware), so the administrator never reaches the policy
        Assert.Equal(HttpStatusCode.NotFound, company.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, comparison.StatusCode);
    }

    private static Dictionary<string, int> Buckets(JsonElement body, string name) =>
        body.GetProperty(name).EnumerateArray().ToDictionary(
            item => item.GetProperty("key").GetString() ?? string.Empty,
            item => item.GetProperty("indicators").GetProperty("sessions").GetInt32());
}
