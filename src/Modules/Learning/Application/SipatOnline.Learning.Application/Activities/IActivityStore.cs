using SipatOnline.Learning.Domain.Activities;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>The games of a participant's day and what they made of each.</summary>
public interface IActivityStore
{
    /// <summary>
    /// The day does not change until the caller's transaction ends: an answer is kept by the place of its game, and this is
    /// what makes the place read after it the place where the answer is kept.
    /// </summary>
    Task HoldDayAsync(Guid trackId, CancellationToken token);

    /// <summary>The games of the day; null when the day is not the participant's.</summary>
    Task<LearningActivities?> FindAsync(LearningParticipant participant, Guid trackId, CancellationToken token);

    /// <summary>Keeps the best points of the game, and the first answer to each question: a later, weaker attempt changes nothing.</summary>
    Task SaveAttemptAsync(LearningParticipant participant, Guid revisionId, LearningActivity activity, GameAttempt attempt, CancellationToken token);

    /// <summary>What the participant said of a game they finished: liked it, did not, or took it back (null).</summary>
    Task SaveReactionAsync(LearningParticipant participant, Guid revisionId, LearningActivity activity, bool? liked, CancellationToken token);
}
