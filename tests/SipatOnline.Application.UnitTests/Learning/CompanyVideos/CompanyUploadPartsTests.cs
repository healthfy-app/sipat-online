using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Application.CompanyVideos.Uploads;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.CompanyVideos;

/// <summary>The company's upload in parts, the way the screen tries first: every step is only of an upload the company opened.</summary>
public sealed class CompanyUploadPartsTests
{
    private const string Upload = "upload-1";

    private readonly CompanyVideoScene scene = new();

    [Fact]
    public async Task It_is_kept_as_the_companys_from_its_start()
    {
        var opening = await Start(scene).HandleAsync(new StartCompanyChunkedUploadCommand("video/mp4", 2_000), default);

        var ticket = opening.Value.Ticket!;
        Assert.Equal(Upload, ticket.UploadId);
        Assert.Equal((ticket.VideoId, scene.Company!.Value), (Assert.Single(scene.Opened.Opened).Key, scene.Opened.Opened[ticket.VideoId]));
    }

    [Fact]
    public async Task One_that_is_refused_or_has_nowhere_to_go_is_kept_as_nobodys()
    {
        var full = new CompanyVideoScene(Guid.NewGuid(), new FakeCompanyVideoAccounts { Room = new CompanyVideoRoom(900, 1_000) });
        scene.Library.Bucket = new FakeVideoBucket(scene.Library.Journal) { IsEnabled = false };

        Assert.Equal(CompanyVideoErrors.QuotaExceeded(900, 1_000),
            (await Start(full).HandleAsync(new StartCompanyChunkedUploadCommand("video/mp4", 101), default)).Error);
        // with the direct upload off, the browser goes to the form
        Assert.Null((await Start(scene).HandleAsync(new StartCompanyChunkedUploadCommand("video/mp4", 101), default)).Value.Ticket);
        Assert.Empty(full.Opened.Opened);
        Assert.Empty(scene.Opened.Opened);
    }

    [Fact]
    public async Task Its_parts_are_signed_listed_and_joined_for_the_company_that_opened_it()
    {
        scene.Library.Bucket = new FakeVideoBucket(scene.Library.Journal) { Parts = [new StoredUploadPart(1, 1_000)] };
        var videoId = Guid.NewGuid();
        scene.Opened.Opened[videoId] = scene.Company!.Value;

        Assert.Equal([2, 3], (await Sign(scene, videoId, 2, 3)).Value.Select(part => part.PartNumber));
        Assert.Equal([1], (await List(scene, videoId)).Value.Select(part => part.PartNumber));
        Assert.True((await Finish(scene, videoId)).IsSuccess);
    }

    [Fact]
    public async Task In_another_companys_upload_no_step_goes_on_and_none_says_it_is_there()
    {
        scene.Library.Bucket = new FakeVideoBucket(scene.Library.Journal) { Parts = [new StoredUploadPart(1, 1_000)] };
        var theirs = Guid.NewGuid();
        scene.Opened.Opened[theirs] = Guid.NewGuid();

        foreach (var videoId in new[] { theirs, Guid.NewGuid() })
        {
            Assert.Equal(CompanyVideoErrors.UploadNotFound, (await Sign(scene, videoId, 1)).Error);
            Assert.Equal(CompanyVideoErrors.UploadNotFound, (await List(scene, videoId)).Error);
            Assert.Equal(CompanyVideoErrors.UploadNotFound, (await Finish(scene, videoId)).Error);
        }

        Assert.Null(scene.Library.Bucket.Signed);
    }

    [Fact]
    public async Task A_company_that_lost_the_plan_in_the_middle_does_not_go_on()
    {
        var gold = new CompanyVideoScene { Plan = CompanyPlan.Ouro };
        var videoId = Guid.NewGuid();
        gold.Opened.Opened[videoId] = gold.Company!.Value;

        Assert.Equal(CompanyVideoErrors.PlanRequired, (await Sign(gold, videoId, 1)).Error);
        Assert.Equal(CompanyVideoErrors.PlanRequired, (await List(gold, videoId)).Error);
        Assert.Equal(CompanyVideoErrors.PlanRequired, (await Finish(gold, videoId)).Error);
    }

    private static StartCompanyChunkedUpload Start(CompanyVideoScene scene) =>
        new(scene.Sending, scene.Uploads, new StartChunkedVideoUpload(scene.Library.Access, scene.Library.Acceptance, scene.Library.Bucket, scene.Library.Library));

    private static Task<Result<IReadOnlyList<SignedUploadPart>>> Sign(CompanyVideoScene scene, Guid videoId, params int[] parts) =>
        new SignCompanyUploadParts(scene.Sending, new SignUploadParts(scene.Library.Chunked, scene.Library.Bucket, scene.Library.Links))
            .HandleAsync(new SignCompanyUploadPartsCommand(videoId, Upload, parts), default);

    private static Task<Result<IReadOnlyList<StoredUploadPart>>> List(CompanyVideoScene scene, Guid videoId) =>
        new ListCompanyUploadParts(scene.Sending, new ListUploadParts(scene.Library.Chunked, scene.Library.Bucket, scene.Library.Bucket))
            .HandleAsync(new ListCompanyUploadPartsQuery(videoId, Upload), default);

    private static Task<Result<Done>> Finish(CompanyVideoScene scene, Guid videoId) =>
        new FinishCompanyUpload(scene.Sending, new FinishChunkedUpload(scene.Library.Chunked, scene.Library.Bucket, scene.Library.Bucket))
            .HandleAsync(new FinishCompanyUploadCommand(videoId, Upload), default);
}
