using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Activities;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The games of one day, and what was kept of them.</summary>
internal sealed class FakeActivityStore(LearningActivities? day) : IActivityStore
{
    public List<(LearningActivity Activity, GameAttempt Attempt)> Attempts { get; } = [];

    public List<(LearningActivity Activity, bool? Liked)> Reactions { get; } = [];

    public LearningParticipant? Asked { get; private set; }

    public Task<LearningActivities?> FindAsync(LearningParticipant participant, Guid trackId, CancellationToken token)
    {
        Asked = participant;
        return Task.FromResult(day);
    }

    public Task SaveAttemptAsync(LearningParticipant participant, Guid revisionId, LearningActivity activity, GameAttempt attempt, CancellationToken token)
    {
        Attempts.Add((activity, attempt));
        return Task.CompletedTask;
    }

    public Task SaveReactionAsync(LearningParticipant participant, Guid revisionId, LearningActivity activity, bool? liked, CancellationToken token)
    {
        Reactions.Add((activity, liked));
        return Task.CompletedTask;
    }
}
