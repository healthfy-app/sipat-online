using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>
/// Replaces the groups of a training. A unit or sector being brought in must be an active one of the company; one
/// the training already named stays even if it was put away since. The audit goes in the same save as the change.
/// </summary>
public sealed class SaveTrainingAudience(
    AudienceTraining training,
    ITrainingAudiences audiences,
    AudienceCheck check,
    ICompanyReach companyReach,
    IApplicationUnitOfWork unitOfWork,
    AudienceAudit audit) : IUseCase<AudienceChange, AudienceSaved>
{
    public async Task<Result<AudienceSaved>> HandleAsync(AudienceChange request, CancellationToken cancellationToken)
    {
        // theirs, and not ended: one that ended is for whom it was
        var company = await training.FindAsync(request.SipatId, changes: true, cancellationToken);
        if (!company.IsSuccess) return Result<AudienceSaved>.Failure(company.Error);

        var wanted = AudienceRules.Tidy(request.Targets);
        // no group at all is the whole company, which is not a coordinator's to choose
        if (!(await companyReach.CurrentAsync(cancellationToken)).Owns(new TrainingAudience(wanted)))
            return Result<AudienceSaved>.Failure(new DomainError("sipat.audience.reach", "Escolha só as unidades que você coordena."));
        var before = (await audiences.OfAsync(company.Value, [request.SipatId], cancellationToken))[request.SipatId];
        if (await check.RefuseAsync(company.Value, wanted, before, cancellationToken) is { } refused)
            return Result<AudienceSaved>.Failure(refused);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (await audiences.ReplaceAsync(company.Value, request.SipatId, wanted, cancellationToken))
        {
            await audit.WriteAsync(request.SipatId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return Result<AudienceSaved>.Success(new AudienceSaved(new AudienceView(wanted), before));
    }
}
