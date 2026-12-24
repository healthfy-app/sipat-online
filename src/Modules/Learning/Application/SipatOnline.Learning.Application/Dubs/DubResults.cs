using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>What a try of the dubs queue reads before (what was asked and the text) and keeps after (the outcome).</summary>
public sealed class DubResults(IDubJobs jobs, IPlatformCourseVideoStorage storage, TimeProvider clock)
{
    /// <summary>The request to answer; null when the dub is not there any more.</summary>
    public Task<AskedDub?> AskedAsync(CaptionJob job, CancellationToken cancellationToken) =>
        jobs.AskedAsync(job.VideoId, job.Language, cancellationToken);

    /// <summary>The subtitles the voices speak; null when the video has none in that language.</summary>
    public Task<string?> SubtitlesAsync(CaptionJob job, CancellationToken cancellationToken) =>
        jobs.SubtitlesAsync(job.VideoId, job.Language, cancellationToken);

    /// <summary>
    /// What a try gave (see <see cref="VideoDub.Record"/>). False when the video was deleted meanwhile, its dubs with it: the
    /// sound a try kept since is a file of no video, and goes too.
    /// </summary>
    public async Task<bool> RecordAsync(CaptionJob job, AskedDub asked, DubOutcome outcome, CancellationToken cancellationToken)
    {
        if (await jobs.FindAsync(job.VideoId, job.Language, cancellationToken) is { } dub)
        {
            dub.Record(outcome, asked, clock.GetUtcNow());
            await jobs.SaveAsync(cancellationToken);
            return true;
        }

        if (!await jobs.VideoExistsAsync(job.VideoId, cancellationToken)) await storage.DeleteAsync(job.VideoId, cancellationToken);
        return false;
    }
}
