using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The company says, once, that what it sends is its own to use; who said it stays in its history.</summary>
public sealed class AcceptVideoTerms(
    ITenantContext tenant, ICompanyVideoAccounts accounts, AuditedChange changes, AuditLines lines, TimeProvider clock)
    : IUseCase<AcceptVideoTermsCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(AcceptVideoTermsCommand command, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { IsEmpty: false } company) return LearningErrors.TenantRequired;
        var accepted = await changes.RunAsync(
            async token => Result<bool>.Success(await accounts.AcceptTermsAsync(company.Value, clock.GetUtcNow(), token)),
            // asked again, the first acceptance is the one that stays, and so is its line
            first => first ? [lines.Here("company.video_terms.accepted", "tenant", company.Value)] : [],
            cancellationToken);
        return accepted.AsDone();
    }
}
