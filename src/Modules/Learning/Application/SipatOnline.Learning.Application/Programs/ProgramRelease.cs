using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// Puts a training out with its days, both or neither: a day that cannot be delivered leaves the training as it was. Two
/// people doing it at the same moment go one after the other. The other published trainings of the company stay as they are.
/// </summary>
public sealed class ProgramRelease(
    IProgramTrainings trainings, ProgramChange change, IProgramDelivery delivery, IApplicationUnitOfWork unitOfWork)
{
    public async Task<Result<ProgramApplication>> ReleaseAsync(
        ProgramTraining training, IReadOnlyList<ProgramDay> days, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        // one already out has nothing to publish: its days too are delivered by one person at a time
        await trainings.HoldAsync(training.Id, cancellationToken);
        if (!training.Published && await PublishAsync(training, cancellationToken) is { } refused)
            return Result<ProgramApplication>.Failure(refused);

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
