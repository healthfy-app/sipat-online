namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>
/// Keeps each game beside the video it comes after when the videos of a training change. A game's place is a count of
/// videos, so a video put in or taken out before it would send it to another day. Without its video a game stays in
/// its Título, beside what is left there; a Título left without videos has no place for games, and they leave with them.
/// One that opens a Título goes wherever the Título goes, and leaves with it.
/// </summary>
public static class GamePlaces
{
    /// <summary>The games of a training after it got these Títulos and videos; the ones with no place left are gone.</summary>
    public static IReadOnlyList<GridGame> Follow(TrainingGrid before, IReadOnlyList<GridLesson> lessons, IReadOnlyList<PlacedVideo> videos)
    {
        var moves = HaveToMove(before.Videos, videos);
        return [.. before.Games.Select(Followed).OfType<GridGame>()];

        GridGame? Followed(GridGame game)
        {
            if (game.OpensLessonId is { } opened) return Emptied(before.Videos, videos, opened) ? null : AtOpening(game, lessons, videos);
            if (!moves || game.AfterVideoCount == 0) return game;
            var place = Move(before.Videos, videos, game.AfterVideoCount);
            return place > 0 ? game with { AfterVideoCount = place } : null;
        }
    }

    /// <summary>
    /// A game that opens a Título, counted from the start of the training: after the videos of every Título before it. In the
    /// first one it opens the training, as any game before every video. Null when the Título is not there.
    /// </summary>
    public static GridGame? AtOpening(GridGame game, IReadOnlyList<GridLesson> lessons, IReadOnlyList<PlacedVideo> videos)
    {
        if (game.OpensLessonId is not { } opened) return game;
        Guid[] earlier = [.. lessons.Select(lesson => lesson.Id).TakeWhile(id => id != opened)];
        if (earlier.Length == lessons.Count) return null;
        return earlier.Length == 0
            ? game with { AfterVideoCount = 0, OpensLessonId = null }
            // a video with no Título (old trainings) counts in the first one
            : game with { AfterVideoCount = videos.Count(video => video.LessonId is not { } lesson || earlier.Contains(lesson)) };
    }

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

    /// <summary>The Título had videos and is left with none.</summary>
    private static bool Emptied(IReadOnlyList<PlacedVideo> before, IReadOnlyList<PlacedVideo> after, Guid lesson) =>
        before.Any(video => video.LessonId == lesson) && after.All(video => video.LessonId != lesson);
}
