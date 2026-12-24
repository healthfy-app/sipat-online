using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Activities;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>The games of a delivered day as its participant meets them: the ones between the videos, then the ones in the middle of each.</summary>
public static class ActivityList
{
    /// <param name="counting">
    /// The games that count for the ranking now, not when the training went out: the ranking follows the game's own mark.
    /// </param>
    /// <param name="outcomes">What the participant made of each game so far, by its place in the day.</param>
    public static IReadOnlyList<LearningActivity> Of(LearningContentSnapshot content, IReadOnlyList<LearningLessonProgress> lessons,
        IReadOnlySet<Guid> counting, IReadOnlyDictionary<string, string> outcomes)
    {
        var games = content.Modules.ToDictionary(game => game.Id, game => game with { CountsForRanking = counting.Contains(game.Id) });
        return [.. BetweenVideos(content, lessons, games, outcomes), .. InVideos(content, lessons, games, outcomes)];
    }

    private static IEnumerable<LearningActivity> BetweenVideos(LearningContentSnapshot content, IReadOnlyList<LearningLessonProgress> lessons,
        Dictionary<Guid, GameModule> games, IReadOnlyDictionary<string, string> outcomes)
    {
        var hasExtras = lessons.Any(lesson => lesson.IsBonus);
        foreach (var (placement, index) in content.Placements.Select((item, index) => (item, index)))
        {
            var id = $"placement-{index}";
            // an extra is never watched for progress, so a game placed after it is due after the last house video before it
            var afterVideoCount = !hasExtras ? placement.AfterVideoCount : lessons
                .Where(lesson => !lesson.IsBonus && lesson.Position <= placement.AfterVideoCount)
                .Select(lesson => lesson.Position)
                .DefaultIfEmpty(0)
                .Max();
            yield return new LearningActivity(id, games[placement.ModuleId], afterVideoCount, null, null, outcomes.GetValueOrDefault(id));
        }
    }

    private static IEnumerable<LearningActivity> InVideos(LearningContentSnapshot content, IReadOnlyList<LearningLessonProgress> lessons,
        Dictionary<Guid, GameModule> games, IReadOnlyDictionary<string, string> outcomes)
    {
        for (var video = 0; video < content.Videos.Count && video < lessons.Count; video++)
        {
            foreach (var (checkpoint, index) in content.Videos[video].Checkpoints.Select((item, index) => (item, index)))
            {
                var id = $"{ActivityIds.CheckpointPrefix}{video}-{index}";
                yield return new LearningActivity(id, games[checkpoint.ModuleId], video, lessons[video].Id, checkpoint.TimeMilliseconds,
                    outcomes.GetValueOrDefault(id));
            }
        }
    }
}
