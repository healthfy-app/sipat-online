using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// Deletes a training: the training, its content and the days it had delivered go. One that a participant has started,
/// or that is over, has to be ended first; deleting it then takes the participants' progress and game results with it.
/// What the other modules keep about it goes too. The certificates are never deleted: each one keeps its own copy of the
/// training and stays with the person.
/// </summary>
public sealed class ProgramDeleting(
    ProgramAccess access,
    IProgramTrainings trainings,
    IEnumerable<ITrainingTraces> traces,
    IApplicationUnitOfWork unitOfWork,
    ProgramAudit audit,
    TimeProvider clock)
{
    public async Task<Result<bool>> DeleteAsync(Guid sipatId, bool justCreated, CancellationToken cancellationToken)
    {
        var found = justCreated ? await access.FindJustCreatedAsync(sipatId, cancellationToken) : await access.FindAsync(sipatId, changes: true, cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var sipat = found.Value;
        var use = await trainings.UseAsync(sipatId, cancellationToken);
        if (!sipat.Cancelled && use.Delivered && sipat.Published && sipat.EndsAt <= clock.GetUtcNow())
            return Result<bool>.Failure(ProgramErrors.Finished);
        if (!sipat.Cancelled && use.Started)
            return Result<bool>.Failure(ProgramErrors.Started);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        foreach (var kept in traces) await kept.EraseAsync(sipat.TenantId, sipatId, cancellationToken);
        await trainings.DeleteAsync(sipat, cancellationToken);
        await audit.WriteAsync(new TenantId(sipat.TenantId), "sipat.deleted", "sipat_event", sipatId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
