using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>What a try of the dubs queue reads before (the voice and the text) and keeps after (the outcome).</summary>
public sealed class DubResults(IDubJobs jobs, IPlatformCourseVideoStorage storage, TimeProvider clock)
{
    /// <summary>The voice asked for the dub, as one of the two voices.</summary>
    public async Task<string> VoiceAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        DubVoices.VoiceOf(await jobs.AskedVoiceAsync(videoId, language, cancellationToken));

    /// <summary>The subtitles the voice speaks; null when the video has none in that language.</summary>
    public Task<string?> SubtitlesAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        jobs.SubtitlesAsync(videoId, language, cancellationToken);

    /// <summary>
    /// What a try gave (see <see cref="VideoDub.Record"/>). False when the video was deleted meanwhile, its dubs with it: the
    /// sound a try kept since is a file of no video, and goes too.
    /// </summary>
    public async Task<bool> RecordAsync(
        Guid videoId, string language, string status, string? error, int? characters, string? speaker, CancellationToken cancellationToken)
    {
        if (await jobs.FindAsync(videoId, language, cancellationToken) is { } dub)
        {
            dub.Record(status, error, characters, speaker, clock.GetUtcNow());
            await jobs.SaveAsync(cancellationToken);
            return true;
        }

        if (!await jobs.VideoExistsAsync(videoId, cancellationToken)) await storage.DeleteAsync(videoId, cancellationToken);
        return false;
    }
}
