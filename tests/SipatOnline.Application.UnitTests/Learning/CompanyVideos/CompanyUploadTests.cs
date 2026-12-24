using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Application.CompanyVideos.Uploads;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.CompanyVideos;

/// <summary>The uploads of a company straight to the bucket: whose each one is, and its room looked at again at the end.</summary>
public sealed class CompanyUploadTests
{
    private static readonly UploadedObject Good = new(200, "video/mp4", FakeVideoBucket.Mp4);

    [Fact]
    public async Task An_upload_is_kept_as_the_company_s_from_its_start()
    {
        var scene = new CompanyVideoScene();
        var start = new StartVideoUpload(scene.Library.Access, scene.Library.Bucket, scene.Library.Links);

        var started = await new StartCompanyVideoUpload(scene.Sending, scene.Uploads, start)
            .HandleAsync(new StartCompanyVideoUploadCommand("video/mp4", 200), default);

        Assert.Equal((started.Value.Ticket!.VideoId, scene.Company!.Value), (Assert.Single(scene.Opened.Opened).Key, scene.Opened.Opened[started.Value.Ticket.VideoId]));
    }

    [Fact]
    public async Task What_arrived_becomes_a_video_of_the_company()
    {
        var scene = new CompanyVideoScene();
        var videoId = Open(scene, Good);

        var completed = await CompleteAsync(scene, videoId);

        Assert.Equal((videoId, scene.Company), (completed.Value.Id, completed.Value.OwnerTenantId));
        Assert.Equal(scene.Company, scene.Accounts.Held);
        // the record stays: asked again after a lost answer, it is "already completed", not "not found"
        Assert.Equal(VideoErrors.UploadAlreadyCompleted, (await CompleteAsync(scene, videoId)).Error);
    }

    [Fact]
    public async Task What_arrived_and_does_not_fit_leaves_the_bucket_and_cannot_be_completed_later()
    {
        var scene = new CompanyVideoScene(Guid.NewGuid(), new FakeCompanyVideoAccounts { Room = new CompanyVideoRoom(900, 1_000) });
        var videoId = Open(scene, Good);

        var completed = await CompleteAsync(scene, videoId);

        Assert.Equal(CompanyVideoErrors.QuotaExceeded(900, 1_000), completed.Error);
        Assert.Equal((scene.Company, videoId), (scene.Accounts.Held, scene.Accounts.Except));
        Assert.Equal(["bucket:promote", "bucket:delete", "begin", "bucket:delete", "storage:delete"], scene.Library.Journal);
        Assert.Empty(scene.Library.Library.Videos);
        Assert.Equal(VideoErrors.UploadNotFound, (await CompleteAsync(scene, videoId)).Error);
    }

    [Fact]
    public async Task The_upload_of_another_company_is_not_found()
    {
        var scene = new CompanyVideoScene();
        var videoId = Guid.NewGuid();
        scene.Opened.Opened[videoId] = Guid.NewGuid();

        Assert.Equal(CompanyVideoErrors.UploadNotFound, (await CompleteAsync(scene, videoId)).Error);
        Assert.Empty(scene.Library.Library.Videos);
    }

    [Fact]
    public async Task Given_up_nobody_sends_to_it_again()
    {
        var scene = new CompanyVideoScene();
        var videoId = Open(scene, arrived: null);
        var library = scene.Library;
        var abort = new AbortChunkedUpload(library.Chunked, library.Bucket, library.Library, library.Access, library.Changes);

        var aborted = await new AbortCompanyUpload(scene.Sending, scene.Uploads, abort).HandleAsync(new AbortCompanyUploadCommand(videoId, "upload-1"), default);

        Assert.True(aborted.IsSuccess);
        Assert.Empty(scene.Opened.Opened);
    }

    private static Guid Open(CompanyVideoScene scene, UploadedObject? arrived)
    {
        // a company opens its upload without a name: nothing shows in the library until it is whole
        var videoId = Guid.NewGuid();
        scene.Opened.Opened[videoId] = scene.Company!.Value;
        scene.Library.Bucket.Arrived = arrived;
        return videoId;
    }

    private static Task<Result<PlatformCourseVideo>> CompleteAsync(CompanyVideoScene scene, Guid videoId)
    {
        var library = scene.Library;
        var complete = new CompleteVideoUpload(library.Acceptance, library.NewVideos, library.Library, library.Library, library.Bucket, library.Storage);
        return new CompleteCompanyVideoUpload(scene.Sending, complete)
            .HandleAsync(new CompleteCompanyVideoUploadCommand(videoId, "Ergonomia", 60_000), default);
    }
}
