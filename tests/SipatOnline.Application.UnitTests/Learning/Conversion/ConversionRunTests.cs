using SipatOnline.Learning.Application.Conversion;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Conversion;

/// <summary>One conversion from beginning to end: what is made, stored and recorded, and what is left when it stops halfway.</summary>
public sealed class ConversionRunTests
{
    private readonly ClaimedConversionJob job = new(Guid.NewGuid(), Guid.NewGuid(), Attempts: 1);
    private readonly ConversionScene scene = new();

    [Fact]
    public async Task An_upload_is_stored_once_every_version_is_made_and_its_original_goes_once_that_is_recorded()
    {
        scene.Library.Videos[job.VideoId] = false;

        var outcome = await ConvertAsync();

        Assert.True(outcome.Plan!.MakesFhd1080);
        Assert.Equal(new ConvertedVideo(HasFhd1080: true, 9_000, 60_000), scene.Library.Converted);
        Assert.Equal(
            [
                "open", "make Hd720", "make Sd480", "make Fhd1080", "store Hd720", "store Sd480", "store Fhd1080",
                "begin", "job:done", "video:ready", "video:picture", "commit", "source:delete", "leave"
            ],
            scene.Journal);
    }

    [Fact]
    public async Task A_small_original_gains_no_1080p_and_one_with_no_frame_to_take_no_picture()
    {
        scene.Library.Videos[job.VideoId] = false;
        scene.Bench.Lines = 720;
        scene.Bench.Made = new MadeVideo(9_000, DurationMilliseconds: null, Picture: null);

        await ConvertAsync();

        Assert.Equal(new ConvertedVideo(HasFhd1080: false, 9_000, null), scene.Library.Converted);
        Assert.Equal(["store Hd720", "store Sd480", "begin", "job:done", "video:ready", "commit", "source:delete", "leave"], scene.Journal[^8..]);
    }

    [Fact]
    public async Task A_video_already_online_only_gains_its_480p()
    {
        scene.Library.Videos[job.VideoId] = true;

        Assert.True((await ConvertAsync()).Plan!.AddsSd480Only);

        Assert.Equal(
            ["open", "make Sd480", "store Sd480", "begin", "job:done", "video:480p", "commit", "source:delete", "leave"], scene.Journal);
    }

    [Fact]
    public async Task A_version_that_cannot_be_made_leaves_nothing_stored()
    {
        scene.Library.Videos[job.VideoId] = false;
        scene.Bench.Refused = VideoRendition.Sd480;

        Assert.Equal(ConversionErrors.TookTooLong, (await ConvertAsync()).Error);
        Assert.Equal(["open", "make Hd720", "leave"], scene.Journal);
    }

    [Fact]
    public async Task Without_the_video_or_its_original_there_is_nothing_to_make()
    {
        Assert.Equal(ConversionErrors.DeletedBefore, (await ConvertAsync()).Error);

        scene.Library.Videos[job.VideoId] = false;
        scene.Bench.HasOriginal = false;
        Assert.Equal(ConversionErrors.OriginalGone, (await ConvertAsync()).Error);

        // the bench is opened all the same: what an earlier try left there goes away
        Assert.Equal(["open", "leave", "open", "leave"], scene.Journal);
    }

    [Fact]
    public async Task From_the_moment_another_worker_has_the_job_nothing_more_is_stored()
    {
        scene.Library.Videos[job.VideoId] = false;
        await using var lease = scene.Lease(job.JobId);
        scene.Bench.Meanwhile = () => scene.TakeOverAsync(lease);

        Assert.Equal(ConversionOutcome.Lost, await scene.Run.ConvertAsync(job, lease, default));
        Assert.Equal(["store Hd720", "leave"], scene.Journal[^2..]);
    }

    [Fact]
    public async Task A_job_taken_over_as_it_ends_records_nothing_and_leaves_the_files_to_its_new_owner()
    {
        scene.Library.Videos[job.VideoId] = false;
        scene.Library.TakenOver = true;

        Assert.Equal(ConversionOutcome.Lost, await ConvertAsync());
        Assert.Equal(["store Fhd1080", "begin", "leave"], scene.Journal[^3..]);
    }

    [Fact]
    public async Task A_video_deleted_meanwhile_leaves_no_file_behind_and_the_job_is_not_done()
    {
        scene.Library.Videos[job.VideoId] = false;
        scene.Bench.Meanwhile = () => Task.FromResult(scene.Library.Videos.Remove(job.VideoId));

        Assert.Equal(ConversionErrors.DeletedDuring, (await ConvertAsync()).Error);
        // without its commit the job stays this worker's, to be failed by it
        Assert.Equal(["begin", "job:done", "storage:delete", "leave"], scene.Journal[^4..]);
    }

    [Fact]
    public async Task An_original_that_cannot_be_removed_is_reported_and_the_conversion_stays()
    {
        scene.Library.Videos[job.VideoId] = false;
        scene.Library.KeepsOriginals = true;

        Assert.Null((await ConvertAsync()).Error);
        Assert.Equal([job.VideoId], scene.Library.Done);
        Assert.Equal(["source kept"], scene.Log.Lines);
    }

    private async Task<ConversionOutcome> ConvertAsync()
    {
        await using var lease = scene.Lease(job.JobId);
        return await scene.Run.ConvertAsync(job, lease, default);
    }
}
