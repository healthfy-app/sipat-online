using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Videos;

/// <summary>The upload that goes in one go from the browser to the bucket: its start and its end.</summary>
public sealed class DirectVideoUploadTests
{
    private static readonly UploadedObject Good = new(2_000, "video/mp4", FakeVideoBucket.Mp4);

    [Fact]
    public async Task The_browser_gets_a_link_that_lasts_a_slow_upload()
    {
        var scene = new VideoScene();

        var start = await StartAsync(scene, "video/mp4", 2_000);

        Assert.Equal(DirectUploadStart.Direct, start.Value.Mode);
        Assert.NotNull(start.Value.Ticket);
        Assert.Equal(TimeSpan.FromHours(3), scene.Bucket.LinkLasts);
    }

    [Fact]
    public async Task With_the_direct_upload_off_the_browser_uses_the_form()
    {
        var scene = new VideoScene();
        scene.Bucket = new FakeVideoBucket(scene.Journal) { IsEnabled = false };

        var start = await StartAsync(scene, "video/mp4", 2_000);

        Assert.Equal((DirectUploadStart.Multipart, null), (start.Value.Mode, start.Value.Ticket));
    }

    [Fact]
    public async Task A_file_that_is_no_video_or_is_too_large_is_refused_before_it_is_sent()
    {
        var scene = new VideoScene();

        Assert.Equal(VideoErrors.TypeInvalid, (await StartAsync(scene, "application/pdf", 2_000)).Error);
        Assert.Equal(VideoErrors.SizeInvalid, (await StartAsync(scene, "video/mp4", VideoUploadRules.MaximumSizeBytes + 1)).Error);
    }

    [Fact]
    public async Task What_arrived_becomes_a_video_in_the_place_of_the_one_being_sent()
    {
        var scene = new VideoScene();
        scene.Bucket.Arrived = Good;
        var opened = scene.Keep(VideoScene.Video(PlatformVideoStatus.Uploading));

        var completed = await CompleteAsync(scene, opened.Id);

        Assert.Equal((opened.Id, PlatformVideoStatus.Ready), (completed.Value.Id, completed.Value.Status));
        Assert.Equal(
            ["bucket:promote", "bucket:delete", "begin", "library:delete-uploading", "library:add", "audit:learning.platform_course.video_uploaded", "commit"],
            scene.Journal);
    }

    [Fact]
    public async Task A_copy_is_not_left_behind_when_the_upload_it_came_from_cannot_be_deleted()
    {
        var scene = new VideoScene();
        scene.Bucket.Arrived = Good;
        scene.Bucket.DeleteFails = true;

        await Assert.ThrowsAsync<IOException>(() => CompleteAsync(scene, Guid.NewGuid()));

        Assert.Equal(["bucket:promote", "bucket:delete", "storage:delete"], scene.Journal);
    }

    [Fact]
    public async Task What_arrived_and_is_no_video_leaves_the_bucket()
    {
        var scene = new VideoScene();
        scene.Bucket.Arrived = Good with { Header = "%PDF-1.7 "u8.ToArray() };

        var completed = await CompleteAsync(scene, Guid.NewGuid());

        Assert.Equal(VideoErrors.ContentInvalid, completed.Error);
        Assert.Equal(["bucket:delete"], scene.Journal);
    }

    [Fact]
    public async Task What_is_refused_leaves_its_place_in_the_library_too()
    {
        var scene = new VideoScene();
        scene.Bucket.Arrived = Good with { Header = "%PDF-1.7 "u8.ToArray() };
        var opened = scene.Keep(VideoScene.Video(PlatformVideoStatus.Uploading));

        Assert.Equal(VideoErrors.ContentInvalid, (await CompleteAsync(scene, opened.Id)).Error);
        Assert.Equal(["bucket:delete", "library:delete-uploading"], scene.Journal);
        Assert.Empty(scene.Library.Videos);
    }

    [Fact]
    public async Task When_something_fails_on_the_way_the_file_waits_for_another_try()
    {
        var scene = new VideoScene(converts: true);
        scene.Bucket.Arrived = Good;
        scene.Library = new FakeVideoLibrary(scene.Journal) { FailsToAdd = true };
        var opened = scene.Keep(VideoScene.Video(PlatformVideoStatus.Uploading));

        await Assert.ThrowsAsync<InvalidOperationException>(() => CompleteAsync(scene, opened.Id));

        Assert.DoesNotContain("bucket:delete", scene.Journal);
        scene.Library = new FakeVideoLibrary(scene.Journal, opened);
        Assert.Equal(PlatformVideoStatus.Processing, (await CompleteAsync(scene, opened.Id)).Value.Status);
    }

    [Fact]
    public async Task Moved_out_of_the_bucket_no_other_try_would_find_it_so_nothing_of_it_stays()
    {
        var scene = new VideoScene();
        scene.Bucket.Arrived = Good;
        scene.Library = new FakeVideoLibrary(scene.Journal) { FailsToAdd = true };
        var opened = scene.Keep(VideoScene.Video(PlatformVideoStatus.Uploading));

        await Assert.ThrowsAsync<InvalidOperationException>(() => CompleteAsync(scene, opened.Id));

        Assert.Equal(["bucket:delete", "storage:delete", "library:delete-uploading"], scene.Journal[^3..]);
    }

    [Fact]
    public async Task Asked_again_it_says_it_was_already_completed_and_with_nothing_there_that_it_was_not_found()
    {
        var scene = new VideoScene();
        var ready = scene.Keep(VideoScene.Video());

        Assert.Equal(VideoErrors.UploadAlreadyCompleted, (await CompleteAsync(scene, ready.Id)).Error);
        Assert.Equal(VideoErrors.UploadNotFound, (await CompleteAsync(scene, Guid.NewGuid())).Error);
        Assert.Equal(VideoErrors.UploadNotFound, (await CompleteAsync(scene, Guid.Empty)).Error);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task When_the_library_fails_the_files_nobody_owns_are_removed()
    {
        var scene = new VideoScene();
        scene.Bucket.Arrived = Good;
        scene.Library = new FakeVideoLibrary(scene.Journal) { FailsToAdd = true };

        await Assert.ThrowsAsync<InvalidOperationException>(() => CompleteAsync(scene, Guid.NewGuid()));

        Assert.Equal(["bucket:delete", "storage:delete"], scene.Journal[^2..]);
    }

    [Fact]
    public async Task Completed_twice_at_once_the_file_the_other_one_moved_stays()
    {
        var scene = new VideoScene();
        scene.Bucket = new FakeVideoBucket(scene.Journal) { Arrived = Good, AlreadyMoved = true };

        await Assert.ThrowsAsync<InvalidOperationException>(() => CompleteAsync(scene, Guid.NewGuid()));

        Assert.Equal(["bucket:delete"], scene.Journal);
    }

    private static Task<BuildingBlocks.Domain.Result<DirectUploadStart>> StartAsync(VideoScene scene, string type, long size) =>
        new StartVideoUpload(scene.Access, scene.Bucket, scene.Links).HandleAsync(new StartVideoUploadCommand(type, size), default);

    private static Task<BuildingBlocks.Domain.Result<PlatformCourseVideo>> CompleteAsync(VideoScene scene, Guid videoId) =>
        new CompleteVideoUpload(scene.Acceptance, scene.NewVideos, scene.Library, scene.Library, scene.Bucket, scene.Storage)
            .HandleAsync(new CompleteVideoUploadCommand(videoId, new NewVideoDetails("Ergonomia", 60_000)), default);
}
