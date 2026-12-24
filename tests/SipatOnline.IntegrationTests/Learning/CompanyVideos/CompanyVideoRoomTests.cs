using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.IntegrationTests.Support;
using static SipatOnline.IntegrationTests.Support.CatalogCalls;

namespace SipatOnline.IntegrationTests.Learning.CompanyVideos;

/// <summary>The room a company has for its own videos is one for everybody who sends them.</summary>
public sealed class CompanyVideoRoomTests
{
    private const string Videos = "/api/admin/company-videos/";

    private static readonly byte[] TinyMp4 = [0, 0, 0, 24, 102, 116, 121, 112, 105, 115, 111, 109, 0, 0, 0, 0];

    [DockerFact]
    public async Task Two_videos_sent_together_do_not_share_the_same_room()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await scenario.Send(HttpMethod.Post, $"{Videos}terms", new { }, HttpStatusCode.NoContent);
        // room for one of the two
        long room = TinyMp4.Length + 1;
        await QueryAsync(scenario, db => db.Tenants.Where(company => company.Id == scenario.TenantId)
            .ExecuteUpdateAsync(set => set.SetProperty(company => company.VideoQuotaBytes, room)));

        JsonElement kept = default, refused = default;
        await InLine.RunAsync(scenario.Factory, $"""SELECT 1 FROM tenancy."Tenants" WHERE "Id" = {scenario.TenantId} FOR NO KEY UPDATE""",
            async () => kept = await UploadAsync(scenario.Admin, "Primeiro", HttpStatusCode.Created),
            async () => refused = await UploadAsync(scenario.Admin, "Segundo", HttpStatusCode.Conflict));
        Assert.Equal("company_videos.quota_exceeded", refused.GetProperty("title").GetString());

        // of the refused one nothing stays, in the list or in the history
        var library = await scenario.Get(Videos);
        Assert.Equal(Id(kept), Id(Assert.Single(library.GetProperty("videos").EnumerateArray()).GetProperty("video")));
        Assert.Equal((TinyMp4.Length, room), (library.GetProperty("usedBytes").GetInt64(), library.GetProperty("quotaBytes").GetInt64()));
        Assert.Equal(1, await QueryAsync(scenario, db => db.AuditEntries.CountAsync(entry => entry.Action == "learning.platform_course.video_uploaded")));

        // the first one deleted, its room is free again
        await scenario.Send(HttpMethod.Delete, $"{Videos}{Id(kept)}", new { }, HttpStatusCode.NoContent);
        var again = await UploadAsync(scenario.Admin, "Segundo", HttpStatusCode.Created);
        await scenario.Send(HttpMethod.Delete, $"{Videos}{Id(again)}", new { }, HttpStatusCode.NoContent);
        Assert.Equal(0, (await scenario.Get(Videos)).GetProperty("usedBytes").GetInt64());
    }

    private static async Task<JsonElement> UploadAsync(HttpClient client, string title, HttpStatusCode expected)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        var file = new ByteArrayContent(TinyMp4);
        file.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");
        using var request = new HttpRequestMessage(HttpMethod.Post, Videos)
        {
            Content = new MultipartFormDataContent
            {
                { file, "video", "video.mp4" },
                { new StringContent(title), "title" },
                { new StringContent("1234"), "durationMilliseconds" }
            }
        };
        request.Headers.Add("X-CSRF-TOKEN", token);
        using var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{title}: expected {expected}, received {response.StatusCode}: {text}");
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }
}
