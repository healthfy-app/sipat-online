using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The company says, once, that what it sends is its own to use; who said it stays in its history.</summary>
public sealed class AcceptVideoTerms(
    ITenantContext tenant, ICurrentActor actor, ICompanyVideoAccounts accounts, IApplicationUnitOfWork unitOfWork, IAuditTrail audit, TimeProvider clock)
    : IUseCase<AcceptVideoTermsCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(AcceptVideoTermsCommand command, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { IsEmpty: false } company) return LearningErrors.TenantRequired;
        var now = clock.GetUtcNow();
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        // asked again, the first acceptance is the one that stays, and so is its line
        if (await accounts.AcceptTermsAsync(company.Value, now, cancellationToken))
        {
            await audit.WriteAsync(
                new AuditRecord(actor.UserId ?? AuditActors.System, company, "company.video_terms.accepted", "tenant", company.Value.ToString("D"), now), cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Done.Success;
    }
}
