using SipatOnline.Learning.Application.Captions.Work;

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

    /// <summary>The translation of a video to the queue (see <see cref="VideoCaption.QueueTranslation"/>); saved by the caller. False when it stayed as it was.</summary>
    public static async Task<bool> QueueTranslationAsync(
        this ICaptionJobs jobs, Guid videoId, string language, bool keepRevised, DateTimeOffset now, CancellationToken cancellationToken) =>
        (await jobs.FindOrAddAsync(videoId, language, cancellationToken)).QueueTranslation(keepRevised, now);

    /// <summary>
    /// The translations of many videos to the queue, read with one query whatever the size of the library; saved by the
    /// caller. Made again by themselves: one corrected by a person, or turned off, is left alone.
    /// </summary>
    public static async Task QueueTranslationsAsync(
        this ICaptionJobs jobs, IReadOnlyCollection<Guid> videoIds, string language, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var kept = await jobs.FindManyAsync(videoIds, language, cancellationToken);
        foreach (var videoId in videoIds)
        {
            if (!kept.TryGetValue(videoId, out var caption)) jobs.Add(caption = new VideoCaption(videoId, language));
            caption.QueueTranslation(keepRevised: true, now);
        }
    }
}
