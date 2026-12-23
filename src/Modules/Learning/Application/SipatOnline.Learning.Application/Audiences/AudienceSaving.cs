using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>
/// Replaces the groups of a training. A unit or sector being brought in must be an active one of the company; one
/// the training already named stays even if it was put away since. The audit goes in the same save as the change.
/// </summary>
public sealed class AudienceSaving(
    AudienceTraining training,
    ITrainingAudiences audiences,
    AudienceCheck check,
    ICompanyReach companyReach,
    IApplicationUnitOfWork unitOfWork,
    AudienceAudit audit)
{
    public async Task<Result<AudienceSaved>> SaveAsync(Guid sipatId, IReadOnlyList<AudienceTarget>? targets, CancellationToken cancellationToken)
    {
        // theirs, and not ended: one that ended is for whom it was
        var company = await training.FindAsync(sipatId, changes: true, cancellationToken);
        if (!company.IsSuccess) return company.Error;

        var wanted = AudienceRules.Tidy(targets);
        // no group at all is the whole company, which is not a coordinator's to choose
        if (!(await companyReach.CurrentAsync(cancellationToken)).Owns(new TrainingAudience(wanted))) return AudienceErrors.OutOfReach;
        var before = (await audiences.OfAsync(company.Value, [sipatId], cancellationToken))[sipatId];
        if (await check.RefuseAsync(company.Value, wanted, before, cancellationToken) is { } refused) return refused;

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (await audiences.ReplaceAsync(company.Value, sipatId, wanted, cancellationToken))
        {
            await audit.WriteAsync(sipatId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return Result<AudienceSaved>.Success(new AudienceSaved(company.Value, new AudienceView(wanted), before));
    }
}
