using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Where the subtitles, the translations and the dubs of the videos stand, with what the queue is making now.</summary>
public sealed class CaptionStates(IVideoCaptionRows rows, CaptionQueueSettings settings, VideoCaptionActivity activity)
{
    /// <summary>Where one video stands: its subtitles (if any), waiting, being made now, or why they failed.</summary>
    public async Task<VideoCaptionState> OfAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var captions = await rows.OfVideoAsync(videoId, cancellationToken);
        var dubs = await rows.DubsOfVideoAsync(videoId, cancellationToken);
        var doing = activity.Current is { } run && run.VideoId == videoId ? run.Doing : null;
        var portuguese = captions.FirstOrDefault(row => row.Language == CaptionLanguages.Portuguese);
        return new VideoCaptionState(
            ShownStatus.Of(portuguese?.Status, doing == CaptionLanguages.Portuguese),
            portuguese?.HasVtt ?? false,
            portuguese?.Error,
            portuguese?.UpdatedAt,
            settings.Configured,
            captions.Where(row => row.Language != CaptionLanguages.Portuguese).Select(row => Translation(row, doing)).ToList(),
            dubs.Select(row => Dub(row, doing)).ToList());
    }

    /// <summary>Every video of the library the queue covers, by title, with where its subtitles stand and why they failed.</summary>
    public async Task<IReadOnlyList<VideoCaptionItem>> LibraryAsync(CancellationToken cancellationToken)
    {
        var library = await rows.LibraryAsync(cancellationToken);
        var making = activity.Current?.VideoId;
        return library
            .Select(row => new VideoCaptionItem(
                row.VideoId, row.Title, row.DurationMilliseconds, ShownStatus.Of(row.Status, row.VideoId == making), row.Error, row.Attempts, row.UpdatedAt))
            .OrderBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static VideoCaptionTranslation Translation(CaptionRow row, string? doing) => new(
        row.Language, CaptionLabels.Of(row.Language), ShownStatus.Of(row.Status, doing == row.Language), row.HasVtt, row.Error, row.Revised, row.Engine);

    private static VideoDubState Dub(DubRow row, string? doing) => new(
        row.Language, CaptionLabels.Of(row.Language), ShownStatus.Of(row.Status, doing == QueuedWork.Dubbing(row.Language)),
        row.Speaker is not null, row.Error, row.Speaker, DubVoices.VoiceOf(row.Voice));
}
