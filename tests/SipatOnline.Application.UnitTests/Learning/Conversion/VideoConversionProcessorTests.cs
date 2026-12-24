using SipatOnline.Learning.Application.Conversion;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Conversion;

/// <summary>A conversion that does not end well: what the job, the video and its original are left as, and what is reported.</summary>
public sealed class VideoConversionProcessorTests
{
    private readonly ClaimedConversionJob job = new(Guid.NewGuid(), Guid.NewGuid(), Attempts: 1);
    private readonly ConversionScene scene = new();

    public VideoConversionProcessorTests()
    {
        scene.Library.Videos[job.VideoId] = false;
        scene.Library.Waiting.Enqueue(job);
    }

    [Fact]
    public async Task It_is_busy_while_it_converts_and_has_nothing_to_do_once_the_queue_is_empty()
    {
        var busy = false;
        scene.Bench.Meanwhile = _ => Task.FromResult(busy = scene.Activity.IsBusy);

        Assert.True(await scene.Processor.ProcessNextAsync(default));

        Assert.Equal((true, false), (busy, scene.Activity.IsBusy));
        Assert.Equal(["converted"], scene.Log.Lines);
        Assert.False(await scene.Processor.ProcessNextAsync(default));
    }

    [Fact]
    public async Task A_file_the_converter_refuses_fails_with_its_video_and_its_original_goes()
    {
        scene.Bench.Refused = VideoRendition.Hd720;

        await scene.Processor.ProcessNextAsync(default);

        Assert.Equal(["open", "leave", "begin", "job:failed", "video:failed", "commit", "source:delete"], scene.Journal);
        Assert.Equal((ConversionErrors.TookTooLong.Whole, ConversionErrors.TookTooLong.Text), (scene.Library.JobError, scene.Library.VideoError));
        Assert.Equal(["not converted"], scene.Log.Lines);
    }

    [Fact]
    public async Task What_broke_is_told_to_the_job_and_never_to_who_sent_the_video()
    {
        var full = new IOException("There is not enough space on the disk.");
        scene.Bench.Meanwhile = _ => throw full;

        await scene.Processor.ProcessNextAsync(default);

        Assert.EndsWith(full.Message, scene.Library.JobError, StringComparison.Ordinal);
        Assert.Equal(ConversionErrors.Broke(full).Text, scene.Library.VideoError);
        Assert.DoesNotContain(full.Message, scene.Library.VideoError, StringComparison.Ordinal);
        Assert.Equal(["broke"], scene.Log.Lines);
    }

    [Fact]
    public async Task The_API_stopping_gives_the_job_back_and_fails_nothing()
    {
        using var stopping = new CancellationTokenSource();
        scene.Bench.Meanwhile = stopped => StopAsync(stopping, stopped);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => scene.Processor.ProcessNextAsync(stopping.Token));

        Assert.Equal(["store Hd720", "leave", "job:returned"], scene.Journal[^3..]);
        Assert.Empty(scene.Log.Lines);
    }

    [Fact]
    public async Task A_job_that_cannot_be_given_back_is_reported_and_waits_for_its_lease_to_end()
    {
        using var stopping = new CancellationTokenSource();
        scene.Library.OutOfReach = true;
        scene.Bench.Meanwhile = stopped => StopAsync(stopping, stopped);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => scene.Processor.ProcessNextAsync(stopping.Token));

        Assert.Equal(["not returned"], scene.Log.Lines);
    }

    [Fact]
    public async Task From_the_moment_another_worker_has_the_job_nothing_is_written()
    {
        scene.Bench.Meanwhile = async stopped =>
        {
            scene.Renewal.Answer = _ => Task.FromResult(false);
            await scene.Clock.PassAsync(ConversionScene.Settings.RenewEvery);
            await Task.Delay(TimeSpan.FromSeconds(10), stopped);
        };

        await scene.Processor.ProcessNextAsync(default);

        Assert.Equal(["store Hd720", "leave"], scene.Journal[^2..]);
        Assert.Equal(["taken over"], scene.Log.Lines);
    }

    [Fact]
    public async Task One_that_fails_after_another_worker_took_it_leaves_the_video_and_its_original_alone()
    {
        (scene.Bench.HasOriginal, scene.Library.TakenOver) = (false, true);

        await scene.Processor.ProcessNextAsync(default);

        Assert.Equal(["open", "leave", "begin"], scene.Journal);
        Assert.Equal(["not converted", "failure not recorded"], scene.Log.Lines);
    }

    [Fact]
    public async Task A_failure_that_cannot_be_recorded_does_not_stop_the_worker()
    {
        (scene.Bench.HasOriginal, scene.Library.OutOfReach) = (false, true);

        Assert.True(await scene.Processor.ProcessNextAsync(default));

        Assert.Null(scene.Library.VideoError);
        Assert.Equal(["not converted", "failure not saved"], scene.Log.Lines);
    }

    private static async Task StopAsync(CancellationTokenSource stopping, CancellationToken stopped)
    {
        await stopping.CancelAsync();
        stopped.ThrowIfCancellationRequested();
    }
}
