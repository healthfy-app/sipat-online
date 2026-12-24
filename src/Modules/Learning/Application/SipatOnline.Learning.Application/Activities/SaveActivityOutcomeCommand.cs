using SipatOnline.Learning.Domain.Activities;

namespace SipatOnline.Learning.Application.Activities;

/// <param name="LessonId">
/// The video the page showed the game in, when the page sends it. A game in the middle of a video is known by the video's
/// place, so after extras moved the videos a page opened before could name another video's game.
/// </param>
/// <param name="GameId">The game the page showed, when it sends it, so the answer is kept for it even when the day changed meanwhile.</param>
public sealed record SaveActivityOutcomeCommand(Guid TrackId, string ActivityId, string Outcome, Guid? LessonId = null,
    int Score = 0, int Stars = 0, IReadOnlyList<GameAnswer>? Answers = null, Guid? GameId = null);
