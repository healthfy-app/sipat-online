using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Sipats.Contracts;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Infrastructure.Adapters;

/// <summary>What another module changes in the record of a training, by the training's own rules (<see cref="SipatEvent"/>).</summary>
public sealed class TrainingRecords(PlatformDbContext db, ISipatEventStore store) : ITrainingRecords
{
    public Task<DomainError?> PublishAsync(Guid trainingId, CancellationToken cancellationToken) =>
        ChangeAsync(trainingId,
            // two people publishing at the same moment: for the second one it is out already, which is what they asked for
            training => training.Status == SipatEventStatus.Published ? Result<SipatEvent>.Success(training) : training.Publish(),
            cancellationToken);

    public Task<DomainError?> SetPeriodAsync(Guid trainingId, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken) =>
        ChangeAsync(trainingId, training => training.Update(training.Title.Value, training.Description, startsAt, endsAt), cancellationToken);

    public Task RenameAsync(Guid contentId, string title, CancellationToken cancellationToken) =>
        db.SipatEvents.Where(training => training.CourseId == contentId && training.Title != title)
            .ExecuteUpdateAsync(set => set.SetProperty(training => training.Title, title), cancellationToken);

    public async Task DeleteAsync(Guid trainingId, CancellationToken cancellationToken)
    {
        db.SipatEvents.Remove(await db.SipatEvents.SingleAsync(training => training.Id == trainingId, cancellationToken));
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<DomainError?> ChangeAsync(Guid trainingId, Func<SipatEvent, Result<SipatEvent>> change, CancellationToken cancellationToken)
    {
        var training = await store.FindAsync(trainingId, cancellationToken)
            ?? throw new InvalidOperationException("The training is changed only after it is found to change.");
        var changed = change(training);
        if (!changed.IsSuccess) return changed.Error;
        await store.SaveAsync(changed.Value, cancellationToken);
        return null;
    }
}
