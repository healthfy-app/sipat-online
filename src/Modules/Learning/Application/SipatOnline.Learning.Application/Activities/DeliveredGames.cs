using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Activities;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Domain.Participation;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>The games a day went out with.</summary>
/// <param name="Content">Everything the day went out with, as it was then.</param>
/// <param name="Counting">The games that count for the ranking now: the ranking follows the game's own mark.</param>
public sealed record DeliveredGames(LearningContentSnapshot Content, IReadOnlySet<Guid> Counting)
{
    private static readonly IReadOnlyDictionary<string, string> NoOutcomes = new Dictionary<string, string>();

    /// <param name="outcomes">What the participant made of each game so far, by its place in the day.</param>
    public IReadOnlyList<LearningActivity> PlayedIn(DeliveredDay day, IReadOnlyDictionary<string, string> outcomes) =>
        ActivityList.Of(Content, LearningExperience.Of(day).Lessons, Counting, outcomes);

    /// <summary>The same, by nobody yet.</summary>
    public IReadOnlyList<LearningActivity> Unplayed(DeliveredDay day) => PlayedIn(day, NoOutcomes);
}
