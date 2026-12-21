namespace SipatOnline.Learning.Application.Dubs;

/// <summary>What the operation asks of the dub of a video, and whether there is one to play.</summary>
public sealed class DubCommands(IDubJobs jobs, TimeProvider clock)
{
    /// <summary>
    /// Puts the dub of one video in the queue (again, when it has one: the old sound stays until the new one).
    /// False when the video has no subtitles in that language to speak, or the language has no voice.
    /// </summary>
    public async Task<bool> RequestAsync(Guid videoId, string language, string? asked, CancellationToken cancellationToken)
    {
        if (DubLanguages.RenditionOf(language) is null || !await jobs.HasSubtitlesAsync(videoId, language, cancellationToken))
        {
            return false;
        }

        var dub = await jobs.FindAsync(videoId, language, cancellationToken);
        if (dub is null)
        {
            dub = new VideoDub(videoId, language);
            jobs.Add(dub);
        }

        dub.Request(asked, clock.GetUtcNow());
        await jobs.SaveAsync(cancellationToken);
        return true;
    }

    /// <summary>True once the video has a dub to play in that language (an old one counts while a new one is made).</summary>
    public Task<bool> HasAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        jobs.HasAudioAsync(videoId, language, cancellationToken);
}
