using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>What is put on many videos at once and what is taken off them. Anything else they have stays as it was.</summary>
public sealed record BulkVideoChange(IReadOnlyList<Guid> VideoIds, IReadOnlyList<Guid> Add, IReadOnlyList<Guid> Remove)
{
    /// <summary>In each of the three lists: more than any library has.</summary>
    public const int MaximumIds = 1000;

    /// <summary>The change as it was asked for, with each id once; refused with more than <see cref="MaximumIds"/> of anything.</summary>
    public static Result<BulkVideoChange> Of(IEnumerable<Guid>? videoIds, IEnumerable<Guid>? add, IEnumerable<Guid>? remove)
    {
        var change = new BulkVideoChange(Once(videoIds), Once(add), Once(remove));
        return change.VideoIds.Count > MaximumIds || change.Add.Count > MaximumIds || change.Remove.Count > MaximumIds
            ? VideoErrors.TooManyAtOnce
            : Result<BulkVideoChange>.Success(change);
    }

    /// <summary>What it changes, video by video. One that has everything as asked already is left out.</summary>
    /// <param name="videos">The ones of <see cref="VideoIds"/> that are still there.</param>
    /// <param name="kept">What each of them has now.</param>
    public IReadOnlyList<ChangedVideo> On(IEnumerable<Guid> videos, ILookup<Guid, Guid> kept) =>
        [.. videos.Select(id => new ChangedVideo(id, [.. Add.Except(kept[id])], [.. Remove.Intersect(kept[id])])).Where(video => !video.IsSame)];

    private static IReadOnlyList<Guid> Once(IEnumerable<Guid>? ids) => [.. (ids ?? []).Distinct()];
}
