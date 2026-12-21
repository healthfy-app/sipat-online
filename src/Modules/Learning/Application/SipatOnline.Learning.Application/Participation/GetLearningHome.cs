using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>
/// The participant's home: the list of their days and, for the first hundred, the day with its videos. One read of every
/// day at once, where it used to be the list and then one more read for each day; what each day says is the same as
/// <see cref="ListAssignedTracks"/> and <see cref="GetAssignedTrack"/> tell (a day not open yet goes without videos, a
/// training that ended leaves when the company has a term).
/// </summary>
public sealed class GetLearningHome(LearningActor actor, ILearningStore learningStore, ILateDays lateDays, TrainingWindow window,
    TimeProvider timeProvider) : IUseCase<LearningHomeQuery, LearningHome>
{
    private const int DaysWithVideos = 100;

    public async Task<Result<LearningHome>> HandleAsync(LearningHomeQuery query, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess)
        {
            return Result<LearningHome>.Failure(participant.Error);
        }

        var (tenant, participantId) = (participant.Value.Tenant, participant.Value.Id);
        await lateDays.GiveAsync(tenant, participantId, cancellationToken);
        var freeze = await window.FreezeAsync(cancellationToken);
        var experiences = await learningStore.ListAssignedExperiencesAsync(tenant, participantId, freeze, cancellationToken);
        var tracks = experiences.Select(experience => DayTelling.Told(experience.Track, timeProvider)).ToArray();
        // the freeze already left out what ended; the check of each day stays, as opening it alone would ask it
        var days = experiences.Take(DaysWithVideos)
            .Where(experience => experience.Track.SipatEndsAt is not { } endsAt || !Ended(freeze, endsAt))
            .Select(experience => DayTelling.Told(experience, timeProvider))
            .ToArray();
        return Result<LearningHome>.Success(new LearningHome(tracks, days));
    }

    private static bool Ended(TrainingFreeze freeze, DateTimeOffset endsAt) => freeze.Applies && endsAt <= freeze.EndedBy;
}
