namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>
/// Keeps each game beside the video it comes after when the videos of a training change. A game's place is a count of
/// videos, so a video put in or taken out before it would send it to another day. Without its video a game stays in
/// its Título, beside what is left there; a Título left without videos has no place for games, and they leave with them.
/// </summary>
public static class GamePlaces
{
    /// <summary>The games of a training after its videos changed; the ones with no place left are gone.</summary>
    public static IReadOnlyList<GridGame> Follow(IReadOnlyList<GridGame> games, IReadOnlyList<PlacedVideo> before, IReadOnlyList<PlacedVideo> after) =>
        !HaveToMove(before, after) ? games
            : [.. games.Select(game => game.AfterVideoCount == 0 ? game : game with { AfterVideoCount = Move(before, after, game.AfterVideoCount) })
                .Where((game, index) => game.AfterVideoCount > 0 || games[index].AfterVideoCount == 0)];

    /// <summary>Whether the games have to follow: the training had videos, and they are not the same in the same order.</summary>
    public static bool HaveToMove(IReadOnlyList<PlacedVideo> before, IReadOnlyList<PlacedVideo> after) =>
        before.Count > 0 && !before.Select(video => video.VideoId).SequenceEqual(after.Select(video => video.VideoId));

    /// <summary>
    /// How many videos now come before a game that came after the first <paramref name="videoCount"/> of them (1 or more);
    /// 0 when there is no place left for it.
    /// </summary>
    public static int Move(IReadOnlyList<PlacedVideo> before, IReadOnlyList<PlacedVideo> after, int videoCount)
    {
        var index = Math.Min(videoCount, before.Count) - 1;
        var (videoId, lesson) = (before[index].VideoId, before[index].LessonId);
        var now = after.ToList();
        var own = now.FindIndex(video => video.VideoId == videoId);
        if (own >= 0) return own + 1;

        // the nearest of its Título that stays there: the ones before it first, then the ones after it
        var beside = before.Take(index).Reverse().Concat(before.Skip(index + 1)).Where(video => video.LessonId == lesson)
            .Select(video => now.FindIndex(item => item.VideoId == video.VideoId && item.LessonId == lesson))
            .FirstOrDefault(at => at >= 0, -1);
        return (beside >= 0 ? beside : now.FindLastIndex(video => video.LessonId == lesson)) + 1;
    }
}
