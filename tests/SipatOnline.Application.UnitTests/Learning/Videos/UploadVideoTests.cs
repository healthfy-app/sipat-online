using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Videos;

/// <summary>A video sent through the API in one form.</summary>
public sealed class UploadVideoTests
{
    [Fact]
    public async Task Without_conversion_the_file_is_stored_and_the_video_is_ready_with_its_audit_line()
    {
        var scene = new VideoScene();

        var sent = await SendAsync(scene, new NewVideoDetails("  Ergonomia ", 60_000));

        Assert.Equal(("Ergonomia", PlatformVideoStatus.Ready, 2_000L), (sent.Value.Title, sent.Value.Status, sent.Value.SizeBytes));
        Assert.Equal(["storage:save", "begin", "library:add", "audit:learning.platform_course.video_uploaded", "commit"], scene.Journal);
        Assert.Equal(sent.Value.Id.ToString("D"), Assert.Single(scene.Audit.Records).SubjectId);
    }

    [Fact]
    public async Task With_conversion_it_joins_the_queue_in_the_same_transaction_and_the_worker_wakes_after_it()
    {
        var scene = new VideoScene(converts: true);

        var sent = await SendAsync(scene, new NewVideoDetails("Ergonomia", 60_000));

        Assert.Equal(PlatformVideoStatus.Processing, sent.Value.Status);
        Assert.Equal(
            ["conversion:source", "begin", "library:add", "conversion:enqueue", "audit:learning.platform_course.video_uploaded", "commit", "conversion:wake"],
            scene.Journal);
    }

    [Fact]
    public async Task One_sent_straight_into_a_training_goes_to_its_end_in_the_same_transaction()
    {
        var scene = new VideoScene();
        scene.Course = new PlatformCourse(Guid.NewGuid(), "Altura", null, VideoScene.Now, PlatformCourseStatus.Draft, true, [], []);
        var first = scene.Grids.Kept[scene.Course.Id] = TrainingGrid.Empty.Adding(Guid.NewGuid());

        var sent = await SendAsync(scene, new NewVideoDetails("Ergonomia", 60_000, scene.Course.Id));

        Assert.Equal([.. first.Videos, new PlacedVideo(sent.Value.Id, first.Lessons[0].Id)], scene.Grids.Kept[scene.Course.Id].Videos);
        Assert.Equal(["storage:save", "begin", "library:add", "course:grid", "audit:learning.platform_course.video_uploaded", "commit"], scene.Journal);
    }

    [Theory]
    [InlineData(false, "storage:delete")]
    [InlineData(true, "conversion:discard")]
    public async Task The_file_of_a_video_that_did_not_reach_the_library_is_removed(bool converts, string cleanup)
    {
        var scene = new VideoScene(converts: converts);
        scene.Library = new FakeVideoLibrary(scene.Journal) { FailsToAdd = true };

        await Assert.ThrowsAsync<InvalidOperationException>(() => SendAsync(scene, new NewVideoDetails("Ergonomia", 60_000)));

        Assert.Equal(cleanup, scene.Journal[^1]);
        Assert.DoesNotContain("commit", scene.Journal);
    }

    [Fact]
    public async Task What_is_said_of_the_video_is_checked_before_its_file_is_read()
    {
        var scene = new VideoScene();

        Assert.Equal(VideoErrors.TitleInvalid, (await SendAsync(scene, new NewVideoDetails(" ", 60_000))).Error);
        Assert.Equal(VideoErrors.DurationInvalid, (await SendAsync(scene, new NewVideoDetails("Ergonomia", 0))).Error);
        Assert.Equal(CatalogErrors.CourseNotFound, (await SendAsync(scene, new NewVideoDetails("Ergonomia", 60_000, Guid.NewGuid()))).Error);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task What_the_storage_refuses_is_said_and_nothing_is_kept()
    {
        var scene = new VideoScene();
        scene.Storage = new FakeVideoStorage { Refuses = VideoErrors.ContentInvalid };

        var sent = await SendAsync(scene, new NewVideoDetails("Ergonomia", 60_000));

        Assert.Equal(VideoErrors.ContentInvalid, sent.Error);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task A_company_sends_only_what_it_was_let_in_to_send()
    {
        var company = Guid.NewGuid();
        var scene = new VideoScene(company);

        var refused = await SendAsync(scene, new NewVideoDetails("Ergonomia", 60_000, OwnerId: company));
        scene.Grant.Grant(CatalogPermission.SendVideos, company);
        var sent = await SendAsync(scene, new NewVideoDetails("Ergonomia", 60_000, OwnerId: company));
        // straight into a training of the catalog, never: that is the operation's
        var intoCourse = await SendAsync(scene, new NewVideoDetails("Ergonomia", 60_000, Guid.NewGuid(), company));

        Assert.Equal(CatalogErrors.Forbidden, refused.Error);
        Assert.Equal(company, sent.Value.OwnerTenantId);
        Assert.Equal(CatalogErrors.Forbidden, intoCourse.Error);
    }

    private static Task<BuildingBlocks.Domain.Result<PlatformCourseVideo>> SendAsync(VideoScene scene, NewVideoDetails details) =>
        new UploadVideo(scene.Acceptance, scene.NewVideos, scene.Conversion, scene.Storage)
            .HandleAsync(new UploadVideoCommand(new VideoFile(Stream.Null, "video/mp4", 2_000), details), default);
}
