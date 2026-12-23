using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// Puts a training out with its days, both or neither: a day that cannot be delivered leaves the training as it was. Two
/// people doing it at the same moment go one after the other, and so does who is saving its days: what goes out is what the
/// last one left. The other published trainings of the company stay as they are.
/// </summary>
public sealed class ProgramRelease(
    IProgramTrainings trainings, ProgramChange change, IProgramDelivery delivery, IApplicationUnitOfWork unitOfWork)
{
    /// <param name="read">What goes out, asked for once the training is held: nobody changes it until it is out.</param>
    public async Task<Result<ProgramApplication>> ReleaseAsync(
        Guid trainingId, Func<CancellationToken, Task<Result<ProgramLaunch>>> read, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await trainings.HoldAsync(trainingId, cancellationToken);
        var found = await read(cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var (training, days) = found.Value;
        // one already out has nothing to publish: only its days are delivered
        if (!training.Published && await PublishAsync(training, cancellationToken) is { } refused) return refused;

        var delivered = await delivery.ApplyDaysAsync(training.TenantId, training.Id, days, training.CourseId, cancellationToken);
        if (delivered.IsSuccess) await transaction.CommitAsync(cancellationToken);
        return delivered;
    }

    private async Task<DomainError?> PublishAsync(ProgramTraining training, CancellationToken cancellationToken)
    {
        var published = await change.OnTrainingAsync("sipat.published", training,
            async token => await trainings.PublishAsync(training.Id, token) is { } refused ? refused : Done.Success, cancellationToken);
        return published.IsSuccess ? null : published.Error;
    }
}
