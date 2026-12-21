namespace SipatOnline.Learning.Application.Captions;

/// <summary>The steps the commands and the results of the subtitles queue share.</summary>
public static class CaptionRows
{
    /// <summary>The subtitles of a video in one language, new (and added) when it had none.</summary>
    public static async Task<VideoCaption> FindOrAddAsync(
        this ICaptionJobs jobs, Guid videoId, string language, CancellationToken cancellationToken)
    {
        var caption = await jobs.FindAsync(videoId, language, cancellationToken);
        if (caption is not null)
        {
            return caption;
        }

        caption = new VideoCaption(videoId, language);
        jobs.Add(caption);
        return caption;
    }

    /// <summary>The translation of a video to the queue (see <see cref="VideoCaption.QueueTranslation"/>); saved by the caller.</summary>
    public static async Task QueueTranslationAsync(
        this ICaptionJobs jobs, Guid videoId, string language, bool keepRevised, DateTimeOffset now, CancellationToken cancellationToken) =>
        (await jobs.FindOrAddAsync(videoId, language, cancellationToken)).QueueTranslation(keepRevised, now);
}
