using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Videos;

/// <summary>The upload in parts: opened, sent, joined or given up.</summary>
public sealed class ChunkedVideoUploadTests
{
    [Fact]
    public async Task Opened_with_a_name_the_video_shows_in_the_library_as_being_sent()
    {
        var scene = new VideoScene();

        var opening = await StartAsync(scene, new StartChunkedVideoUploadCommand("video/mp4", VideoUploadParts.SizeBytes + 1, "Ergonomia", 60_000));

        var ticket = opening.Value.Ticket!;
        Assert.Equal(("upload-1", VideoUploadParts.SizeBytes, 2), (ticket.UploadId, ticket.PartSizeBytes, ticket.PartCount));
        Assert.Equal((ticket.VideoId, PlatformVideoStatus.Uploading), (Assert.Single(scene.Library.Videos).Key, scene.Library.Videos[ticket.VideoId].Status));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public async Task Opened_without_a_name_it_is_only_in_the_bucket(string? title)
    {
        var scene = new VideoScene();

        var opening = await StartAsync(scene, new StartChunkedVideoUploadCommand("video/mp4", 2_000, title));

        Assert.NotNull(opening.Value.Ticket);
        Assert.Empty(scene.Library.Videos);
    }

    [Fact]
    public async Task What_would_be_refused_at_the_end_is_refused_before_anything_is_sent()
    {
        var scene = new VideoScene();

        var title = await StartAsync(scene, new StartChunkedVideoUploadCommand("video/mp4", 2_000, new string('a', 201), 60_000));
        var duration = await StartAsync(scene, new StartChunkedVideoUploadCommand("video/mp4", 2_000, "Ergonomia", 86_400_001));

        Assert.Equal((VideoErrors.TitleInvalid, VideoErrors.DurationInvalid), (title.Error, duration.Error));
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Parts_are_signed_once_each_and_only_the_ones_a_video_may_have()
    {
        var scene = new VideoScene();

        var signed = await SignAsync(scene, [1, 2, 2]);

        Assert.Equal([1, 2], signed.Value.Select(part => part.PartNumber));
        Assert.Equal(TimeSpan.FromHours(1), scene.Bucket.LinkLasts);
        Assert.Equal(VideoErrors.UploadPartsInvalid, (await SignAsync(scene, [])).Error);
        Assert.Equal(VideoErrors.UploadPartsInvalid, (await SignAsync(scene, [129])).Error);
        Assert.Equal(VideoErrors.UploadNotFound, (await SignAsync(scene, [1], uploadId: " ")).Error);
    }

    [Fact]
    public async Task The_parts_already_there_are_said_and_an_upload_the_bucket_dropped_is_not_found()
    {
        var scene = new VideoScene();
        var gone = await ListAsync(scene);
        scene.Bucket = new FakeVideoBucket(scene.Journal) { Parts = [new StoredUploadPart(1, VideoUploadParts.SizeBytes)] };
        var there = await ListAsync(scene);

        Assert.Equal(VideoErrors.UploadNotFound, gone.Error);
        Assert.Equal(1, Assert.Single(there.Value).PartNumber);
    }

    [Fact]
    public async Task Once_joined_every_part_is_there_so_the_file_is_not_sent_again()
    {
        var scene = new VideoScene();
        scene.Bucket.Arrived = new UploadedObject(VideoUploadParts.SizeBytes + 1, "video/mp4", FakeVideoBucket.Mp4);

        Assert.Equal([new StoredUploadPart(1, VideoUploadParts.SizeBytes), new StoredUploadPart(2, 1)], (await ListAsync(scene)).Value);
    }

    [Fact]
    public async Task Joined_twice_the_second_time_is_fine_because_the_original_is_there()
    {
        var scene = new VideoScene();
        var nothing = await FinishAsync(scene);
        scene.Bucket.Arrived = new UploadedObject(2_000, "video/mp4", FakeVideoBucket.Mp4);
        var again = await FinishAsync(scene);

        Assert.Equal(VideoErrors.UploadNotFound, nothing.Error);
        Assert.True(again.IsSuccess);
    }

    [Fact]
    public async Task Given_up_its_parts_and_its_place_in_the_library_go()
    {
        var scene = new VideoScene();
        var opened = scene.Keep(VideoScene.Video(PlatformVideoStatus.Uploading));

        var abort = new AbortChunkedUpload(scene.Chunked, scene.Bucket, scene.Library, scene.Access, scene.Changes);
        Assert.True((await abort.HandleAsync(new AbortChunkedUploadCommand(opened.Id, "upload-1"), default)).IsSuccess);

        Assert.Equal(
            ["bucket:abort", "begin", "library:delete-uploading", "audit:learning.platform_course.video_upload_given_up", "commit"], scene.Journal);
        Assert.Empty(scene.Library.Videos);

        // one nobody saw in the library leaves nothing to tell
        Assert.True((await abort.HandleAsync(new AbortChunkedUploadCommand(Guid.NewGuid(), "upload-2"), default)).IsSuccess);
        Assert.Single(scene.Audit.Records);
    }

    private static Task<BuildingBlocks.Domain.Result<ChunkedUploadOpening>> StartAsync(VideoScene scene, StartChunkedVideoUploadCommand command) =>
        new StartChunkedVideoUpload(scene.Access, scene.Acceptance, scene.Bucket, scene.Library).HandleAsync(command, default);

    private static Task<BuildingBlocks.Domain.Result<IReadOnlyList<SignedUploadPart>>> SignAsync(
        VideoScene scene, IReadOnlyList<int> parts, string uploadId = "upload-1") =>
        new SignUploadParts(scene.Chunked, scene.Bucket, scene.Links).HandleAsync(new SignUploadPartsCommand(Guid.NewGuid(), uploadId, parts), default);

    private static Task<BuildingBlocks.Domain.Result<IReadOnlyList<StoredUploadPart>>> ListAsync(VideoScene scene) =>
        new ListUploadParts(scene.Chunked, scene.Bucket, scene.Bucket).HandleAsync(new ListUploadPartsQuery(Guid.NewGuid(), "upload-1"), default);

    private static Task<BuildingBlocks.Domain.Result<BuildingBlocks.Domain.Done>> FinishAsync(VideoScene scene) =>
        new FinishChunkedUpload(scene.Chunked, scene.Bucket, scene.Bucket).HandleAsync(new FinishChunkedUploadCommand(Guid.NewGuid(), "upload-1"), default);
}
