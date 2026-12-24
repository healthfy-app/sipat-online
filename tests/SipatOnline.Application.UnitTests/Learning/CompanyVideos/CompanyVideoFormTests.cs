using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Learning.Videos;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Application.CompanyVideos.Uploads;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.CompanyVideos;

/// <summary>A video the company sends in the form, and one of its own it deletes.</summary>
public sealed class CompanyVideoFormTests
{
    [Fact]
    public async Task What_is_sent_is_the_companys_own_when_it_fits()
    {
        var scene = new CompanyVideoScene(Guid.NewGuid(), new FakeCompanyVideoAccounts { Room = new CompanyVideoRoom(900, 1_000) });
        var upload = new UploadCompanyVideo(scene.Sending,
            new UploadVideo(scene.Library.Acceptance, scene.Library.NewVideos, scene.Library.Conversion, scene.Library.Storage));
        Task<Result<PlatformCourseVideo>> Send(long size) =>
            upload.HandleAsync(new UploadCompanyVideoCommand(new VideoFile(Stream.Null, "video/mp4", size), " Ergonomia ", 60_000), default);

        Assert.Equal(CompanyVideoErrors.QuotaExceeded(900, 1_000), (await Send(101)).Error);
        Assert.Empty(scene.Library.Journal);

        var sent = await Send(100);
        Assert.Equal(("Ergonomia", scene.Company), (sent.Value.Title, sent.Value.OwnerTenantId));
    }

    [Fact]
    public void What_does_not_fit_is_said_in_GB_the_brazilian_way() =>
        Assert.Contains("usa 1,5 GB de 20 GB", CompanyVideoErrors.QuotaExceeded(3L << 29, CompanyVideoQuota.StandardBytes).Message, StringComparison.Ordinal);

    [Fact]
    public async Task One_of_its_own_leaves_with_its_files_and_no_other_goes_with_it()
    {
        var scene = new VideoScene(Guid.NewGuid());
        var company = scene.Tenant.CurrentTenantId!.Value.Value;
        var (own, kept) = (scene.Keep(VideoScene.Video(owner: company)), scene.Keep(VideoScene.Video(owner: company)));

        Assert.True((await Delete(scene).HandleAsync(new DeleteCompanyVideoCommand(own.Id), default)).IsSuccess);

        Assert.Equal([kept.Id], scene.Library.Videos.Keys);
        Assert.Equal(["begin", "library:hold", "library:delete", "audit:learning.platform_course.video_deleted", "commit", "storage:delete"], scene.Journal);
        Assert.True(scene.Grant.Covers(CatalogPermission.DeleteVideo, own.Id));
        Assert.False(scene.Grant.Covers(CatalogPermission.DeleteVideo, kept.Id));
    }

    [Fact]
    public async Task The_operations_and_another_companys_are_as_if_they_did_not_exist()
    {
        var scene = new VideoScene(Guid.NewGuid());
        var (operations, theirs) = (scene.Keep(VideoScene.Video()), scene.Keep(VideoScene.Video(owner: Guid.NewGuid())));

        foreach (var videoId in new[] { operations.Id, theirs.Id, Guid.NewGuid() })
        {
            Assert.Equal(VideoErrors.NotFound, (await Delete(scene).HandleAsync(new DeleteCompanyVideoCommand(videoId), default)).Error);
            Assert.False(scene.Grant.Covers(CatalogPermission.DeleteVideo, videoId));
        }

        Assert.Equal(2, scene.Library.Videos.Count);
        Assert.Equal(LearningErrors.TenantRequired,
            (await Delete(new VideoScene()).HandleAsync(new DeleteCompanyVideoCommand(operations.Id), default)).Error);
    }

    [Fact]
    public async Task One_still_in_use_stays_and_the_refusal_says_where()
    {
        var company = Guid.NewGuid();
        var scene = new VideoScene(company);
        var used = VideoScene.Video(owner: company);
        scene.Library = new FakeVideoLibrary(scene.Journal, used) { Usage = new VideoUsage(1, 0) };

        Assert.Equal(VideoErrors.InUse("1 treinamento"), (await Delete(scene).HandleAsync(new DeleteCompanyVideoCommand(used.Id), default)).Error);
        Assert.Equal(["begin", "library:hold"], scene.Journal);
    }

    private static DeleteCompanyVideo Delete(VideoScene scene) =>
        new(scene.Tenant, scene.Changeable, scene.Grant, new DeleteVideo(scene.Access, scene.Library, scene.Library, scene.Storage, scene.Changes));
}
