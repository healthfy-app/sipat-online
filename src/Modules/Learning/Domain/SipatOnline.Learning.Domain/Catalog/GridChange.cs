namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>What a change made of what a training holds.</summary>
/// <param name="Changed">Whether anybody would see it different: asking for what was already there changes nothing.</param>
/// <param name="NewVideos">The videos that were not in it.</param>
public sealed record GridChange(bool Changed, IReadOnlyList<Guid> NewVideos)
{
    public static GridChange Between(TrainingGrid before, TrainingGrid after) => new(
        !(after.Lessons.SequenceEqual(before.Lessons) && after.Videos.SequenceEqual(before.Videos) && Turns(after).SequenceEqual(Turns(before))),
        [.. after.Videos.Select(video => video.VideoId).Except(before.Videos.Select(video => video.VideoId))]);

    /// <summary>
    /// The games by where they open and their turn there. The number of the turn does not count: one screen numbers the games of
    /// the whole training, the other those of each day, and the same games in the same places are the same.
    /// </summary>
    private static IEnumerable<(Guid Game, int AfterVideo, Guid? Opens)> Turns(TrainingGrid grid) => grid.Games
        .OrderBy(game => game.AfterVideoCount).ThenBy(game => game.OpensLessonId).ThenBy(game => game.Order)
        .Select(game => (game.ModuleId, game.AfterVideoCount, game.OpensLessonId));
}
