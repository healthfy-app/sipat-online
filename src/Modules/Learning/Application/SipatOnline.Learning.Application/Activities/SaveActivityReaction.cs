using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>What the participant says of the game on its result screen: liked it, did not, or took it back.</summary>
public sealed class SaveActivityReaction(ParticipantActivities days, IActivityStore store, IApplicationUnitOfWork unitOfWork)
    : IUseCase<SaveActivityReactionCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(SaveActivityReactionCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var day = await days.HoldAsync(command.TrackId, cancellationToken);
        if (!day.IsSuccess) return day.Error;

        var (participant, activities) = day.Value;
        if (activities.Find(command.ActivityId, command.GameId, lessonId: null) is not { } activity) return ActivityErrors.Unknown;
        await store.SaveReactionAsync(participant, activities.RevisionId, activity, command.Liked, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Done.Success;
    }
}
