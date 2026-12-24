using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Activities;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>Keeps what the participant made of a game: finished, with the points and the answers, or skipped.</summary>
public sealed class SaveActivityOutcome(ParticipantActivities days, IActivityStore store, IApplicationUnitOfWork unitOfWork)
    : IUseCase<SaveActivityOutcomeCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(SaveActivityOutcomeCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var day = await days.HoldAsync(command.TrackId, cancellationToken);
        if (!day.IsSuccess) return day.Error;

        var (participant, activities) = day.Value;
        var activity = activities.Find(command.ActivityId, command.GameId, command.LessonId);
        if (command.Outcome is not (ActivityOutcomes.Completed or ActivityOutcomes.Skipped) || (activity is null && command.GameId is null))
            return ActivityErrors.OutcomeInvalid;
        // the game left the day while the page was open, or the place now is of another video
        if (activity is null || (command.LessonId is Guid shown && activity.LessonId is Guid actual && shown != actual))
            return ActivityErrors.Stale;

        var attempt = command.Outcome == ActivityOutcomes.Completed
            ? GameAttempt.Completed(activity.Module, command.Score, command.Stars, command.Answers)
            : GameAttempt.Skipped;
        await store.SaveAttemptAsync(participant, activities.RevisionId, activity, attempt, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Done.Success;
    }
}
