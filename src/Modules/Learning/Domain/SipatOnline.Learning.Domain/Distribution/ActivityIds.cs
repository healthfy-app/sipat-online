using System.Globalization;

namespace SipatOnline.Learning.Domain.Distribution;

/// <summary>The ids of the games of a day (between the videos, in the middle of one, kept aside), and where answers go when they change.</summary>
public static class ActivityIds
{
    /// <summary>
    /// Where the answers go when a day's games change: each follows its game (in the same spot first, then wherever the
    /// game is now). Those of a game that left are kept aside, and come back with it. Every game of the day moves, answered
    /// so far or not: an answer given while the day changes goes along. The ones answered choose their place first.
    /// </summary>
    public static List<(string From, string To)> ActivityMoves(LearningContentSnapshot previous, IReadOnlyList<string> oldReferences,
        LearningContentSnapshot next, IReadOnlyList<string> nextReferences, IReadOnlyCollection<string> answered)
    {
        var before = Activities(previous, oldReferences);
        var places = before.ToDictionary(item => item.Id);
        // an answer with no place in the day was kept aside by an earlier change: its game may be back
        var answers = answered.Order(StringComparer.Ordinal)
            .Select(id => places.TryGetValue(id, out var place) ? place : new ActivityPlace(id, AsideGame(id), null)).ToArray();
        var unanswered = before.ExceptBy(answered, place => place.Id).ToArray();
        var free = Activities(next, nextReferences);
        var landing = new Dictionary<string, string>();
        foreach (var (group, sameSpot) in new[] { (answers, true), (answers, false), (unanswered, true), (unanswered, false) })
        {
            foreach (var answer in group.Where(item => item.Game is not null && !landing.ContainsKey(item.Id)))
            {
                var at = free.FindIndex(place => place.Game == answer.Game && (!sameSpot || place.Spot == answer.Spot));
                if (at < 0) continue;
                landing[answer.Id] = free[at].Id;
                free.RemoveAt(at);
            }
        }

        var used = answered.ToHashSet();
        var moves = new List<(string From, string To)>();
        foreach (var answer in answers.Concat(unanswered))
        {
            if (landing.TryGetValue(answer.Id, out var place))
            {
                if (place != answer.Id) moves.Add((answer.Id, place));
            }
            else if (!answer.Id.StartsWith(AsidePrefix, StringComparison.Ordinal))
            {
                var number = 0;
                while (!used.Add($"{AsidePrefix}{answer.Game ?? Guid.Empty:N}-{number}")) number++;
                moves.Add((answer.Id, $"{AsidePrefix}{answer.Game ?? Guid.Empty:N}-{number}"));
            }
        }
        return moves;
    }

    /// <summary>
    /// Where the answers to the games in the middle of a video go when the video has another place in the day. Every game
    /// of the video moves, answered so far or not: an answer given while the day changes goes along.
    /// </summary>
    public static IReadOnlyList<(string From, string To)> VideoMoves(
        LearningContentSnapshot content, IEnumerable<(int From, int To)> videos, IReadOnlyCollection<string> answered)
    {
        var moves = new List<(string From, string To)>();
        foreach (var (from, to) in videos.Where(video => video.From != video.To))
        {
            var place = OfVideo(from);
            moves.AddRange(content.Videos[from].Checkpoints.Select((_, index) => InVideo(from, index))
                .Union(answered.Where(id => id.StartsWith(place, StringComparison.Ordinal)))
                .Select(id => (id, OfVideo(to) + id[place.Length..])));
        }

        return moves;
    }

    private static List<ActivityPlace> Activities(LearningContentSnapshot content, IReadOnlyList<string> references)
    {
        var result = content.Placements.Select((item, index) => new ActivityPlace(Between(index), item.ModuleId, "between")).ToList();
        for (var video = 0; video < content.Videos.Count && video < references.Count; video++)
            foreach (var (checkpoint, index) in content.Videos[video].Checkpoints.Select((item, index) => (item, index)))
                result.Add(new ActivityPlace(InVideo(video, index), checkpoint.ModuleId, references[video]));
        return result;
    }

    /// <summary>The game of an answer kept aside (<c>aside-{game}-{n}</c>), or null when the id is not one.</summary>
    private static Guid? AsideGame(string activityId) =>
        activityId.StartsWith(AsidePrefix, StringComparison.Ordinal)
            && Guid.TryParseExact(activityId[AsidePrefix.Length..].Split('-')[0], "N", out var game) && game != Guid.Empty ? game : null;

    /// <summary>The answers of a game that left the day: no game of a day has such an id, so they wait there.</summary>
    public const string AsidePrefix = "aside-";

    /// <summary>An answer on its way from one place to another, inside the transaction that moves it.</summary>
    public const string MovingPrefix = "moving-";

    private const string CheckpointPrefix = "checkpoint-";

    /// <summary>The id of a game between two videos, by its place in the day.</summary>
    public static string Between(int index) => $"placement-{index}";

    /// <summary>The id of a game in the middle of a video, by the place of the video in the day and of the game in the video.</summary>
    public static string InVideo(int video, int index) => $"{OfVideo(video)}{index}";

    /// <summary>How the ids of the games of a video start.</summary>
    private static string OfVideo(int video) => $"{CheckpointPrefix}{video}-";

    /// <summary>A game in the middle of a video, not between two of them.</summary>
    public static bool IsInTheMiddle(string activityId) => activityId.StartsWith(CheckpointPrefix, StringComparison.Ordinal);

    /// <summary>The 0-based lesson index of a checkpoint activity id (<c>checkpoint-{index}-{n}</c>), or null when it is not one.</summary>
    public static int? CheckpointLessonIndex(string activityId)
    {
        var parts = activityId[CheckpointPrefix.Length..].Split('-');
        return parts.Length == 2
            && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var index)
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out _)
            ? index : null;
    }
}
