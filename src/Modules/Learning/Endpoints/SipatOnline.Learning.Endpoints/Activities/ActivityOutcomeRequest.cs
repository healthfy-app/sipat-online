using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Domain.Activities;

namespace SipatOnline.Learning.Endpoints.Activities;

/// <summary>What a participant made of a game.</summary>
/// <param name="LessonId">The video a game in the middle of a video was shown in (optional).</param>
/// <param name="Score">The points the game gave.</param>
/// <param name="Stars">The stars the game gave.</param>
/// <param name="Answers">Each question as it was answered.</param>
/// <param name="GameId">The game the page showed (optional), so the answer is kept for it even when the day changed meanwhile.</param>
public sealed record ActivityOutcomeRequest(string Outcome, Guid? LessonId = null, int? Score = null, int? Stars = null,
    IReadOnlyList<GameAnswer>? Answers = null, Guid? GameId = null)
{
    /// <summary>More than any game asks: a longer list is cut.</summary>
    public const int MaximumAnswers = 60;

    public SaveActivityOutcomeCommand On(Guid trackId, string activityId) =>
        new(trackId, activityId, Outcome, LessonId, Score ?? 0, Stars ?? 0, Answers?.Take(MaximumAnswers).ToArray(), GameId);
}
