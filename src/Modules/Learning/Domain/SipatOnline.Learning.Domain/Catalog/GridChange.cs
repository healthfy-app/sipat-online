namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>What a change made of what a training holds.</summary>
/// <param name="Changed">Whether anything is different: asking for what was already there changes nothing.</param>
/// <param name="NewVideos">The videos that were not in it.</param>
public sealed record GridChange(bool Changed, IReadOnlyList<Guid> NewVideos)
{
    public static GridChange Between(TrainingGrid before, TrainingGrid after) => new(
        !(after.Lessons.SequenceEqual(before.Lessons) && after.Videos.SequenceEqual(before.Videos) && after.Games.SequenceEqual(before.Games)),
        [.. after.Videos.Select(video => video.VideoId).Except(before.Videos.Select(video => video.VideoId))]);
}
