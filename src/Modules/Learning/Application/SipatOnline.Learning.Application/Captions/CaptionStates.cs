using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Where the subtitles, the translations and the dubs of the videos stand, with what the queue is making now.</summary>
public sealed class CaptionStates(IVideoCaptionRows rows, IVideoCasts casts, CaptionQueueSettings settings, VideoCaptionActivity activity)
{
    /// <summary>Where one video stands: its subtitles (if any), waiting, being made now, or why they failed.</summary>
    public async Task<VideoCaptionState> OfAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var captions = await rows.OfVideoAsync(videoId, cancellationToken);
        var dubs = await rows.DubsOfVideoAsync(videoId, cancellationToken);
        var people = dubs.Any(HasEachVoice) ? await PeopleAsync(videoId, cancellationToken) : [];
        var doing = activity.Current is { } run && run.VideoId == videoId ? run.Doing : null;
        var portuguese = captions.FirstOrDefault(row => row.Language == CaptionLanguages.Portuguese);
        return new VideoCaptionState(
            ShownStatus.Of(portuguese?.Status, doing == CaptionLanguages.Portuguese),
            portuguese?.HasVtt ?? false,
            portuguese?.Error,
            portuguese?.UpdatedAt,
            settings.Configured,
            captions.Where(row => row.Language != CaptionLanguages.Portuguese).Select(row => Translation(row, doing)).ToList(),
            dubs.Select(row => Dub(row, doing, HasEachVoice(row) ? people : [])).ToList());
    }

    /// <summary>Every video of the library the queue covers, by title, with where its subtitles stand and why they failed.</summary>
    public async Task<IReadOnlyList<VideoCaptionItem>> LibraryAsync(CancellationToken cancellationToken)
    {
        var library = await rows.LibraryAsync(cancellationToken);
        // its translation or its dub being made does not make its subtitles again
        var making = activity.Current is { Doing: CaptionLanguages.Portuguese } run ? run.VideoId : (Guid?)null;
        return library
            .Select(row => new VideoCaptionItem(
                row.VideoId, row.Title, row.DurationMilliseconds, ShownStatus.Of(row.Status, row.VideoId == making), row.Error, row.Attempts, row.UpdatedAt))
            .OrderBy(item => item.Title, Portuguese.ByName)
            .ToList();
    }

    private static VideoCaptionTranslation Translation(CaptionRow row, string? doing) => new(
        row.Language, CaptionWords.NameOf(row.Language), ShownStatus.Of(row.Status, doing == row.Language), row.HasVtt, row.Error, row.Revised, row.Engine);

    private static VideoDubState Dub(DubRow row, string? doing, IReadOnlyList<VideoDubPerson> people) => new(
        row.Language, CaptionWords.NameOf(row.Language), ShownStatus.Of(row.Status, doing == QueuedWork.Dubbing(row.Language)),
        row.Speaker is not null, row.Error, row.Speaker, DubVoices.Kept(row.Voice), people);

    private static bool HasEachVoice(DubRow row) => DubVoices.Kept(row.Voice) == DubVoices.Each;

    /// <summary>The people of the video, in the order they come in; none while nobody listened to it.</summary>
    private async Task<IReadOnlyList<VideoDubPerson>> PeopleAsync(Guid videoId, CancellationToken cancellationToken) =>
        await casts.FindAsync(videoId, cancellationToken) is { } cast
            ? cast.People.Select(person => new VideoDubPerson(person.Number, person.Role.Voice, cast.FirstHeard(person.Number))).ToList()
            : [];
}
