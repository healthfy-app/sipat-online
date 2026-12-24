using System.Net;
using System.Text.Json;
using PdfSharp.Pdf.IO;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Quality;

/// <summary>
/// The comparison of companies in a period and the summary of one page to download.
/// </summary>
public sealed class PlaybackQualityComparisonApiTests : QualityDashboardScene
{
    [DockerFact]
    public async Task Compares_companies_that_had_a_sipat_in_the_period()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        var data = await Seed(factory);
        using var operatorClient = await OperatorClient(factory);

        var body = await Get(operatorClient, "/api/platform/playback-quality?from=2026-11-01&to=2026-11-30");

        Assert.Equal("2026-11-01", body.GetProperty("from").GetString());
        var companies = body.GetProperty("companies").EnumerateArray().ToDictionary(
            item => item.GetProperty("companyId").GetGuid(), item => item.GetProperty("indicators"));
        Assert.Equal(3, companies.Count);
        Assert.Equal(4, companies[CompanyId].GetProperty("sessions").GetInt32());
        var empty = companies[data.CompanyWithoutSessions];
        Assert.Equal(0, empty.GetProperty("sessions").GetInt32());
        Assert.Equal(JsonValueKind.Null, empty.GetProperty("neverStartedPercent").GetProperty("value").ValueKind);
        Assert.Equal(JsonValueKind.Null, empty.GetProperty("neverStartedPercent").GetProperty("level").ValueKind);
        Assert.DoesNotContain(data.CompanyOutsidePeriod, companies.Keys);

        var invalid = await Get(operatorClient, "/api/platform/playback-quality?from=2026-12-01&to=2026-11-01", HttpStatusCode.BadRequest);
        Assert.Equal("learning.playback_quality.period_invalid", invalid.GetProperty("code").GetString());
        var tooLong = await Get(operatorClient, "/api/platform/playback-quality?from=2025-01-01&to=2026-11-30", HttpStatusCode.BadRequest);
        Assert.Equal("learning.playback_quality.period_invalid", tooLong.GetProperty("code").GetString());
    }

    [DockerFact]
    public async Task Downloads_a_one_page_summary()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        var data = await Seed(factory);
        using var operatorClient = await OperatorClient(factory);

        using var response = await operatorClient.GetAsync(
            $"/api/platform/companies/{CompanyId:D}/playback-quality/summary.pdf?sipatId={data.SipatA}&day=1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("qualidade-video-integration-test.pdf", response.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        using var stream = new MemoryStream(bytes);
        using var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        Assert.Equal(1, pdf.PageCount);
        Assert.Equal("Monitor de Desempenho - Integration Test", pdf.Info.Title);
    }

    [DockerFact]
    public async Task Downloads_the_summary_even_without_sessions()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        var data = await Seed(factory);
        using var operatorClient = await OperatorClient(factory);

        using var response = await operatorClient.GetAsync(
            $"/api/platform/companies/{CompanyId:D}/playback-quality/summary.pdf?sipatId={data.SipatB}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var stream = new MemoryStream(await response.Content.ReadAsByteArrayAsync());
        using var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        Assert.Equal(1, pdf.PageCount);
    }
}
