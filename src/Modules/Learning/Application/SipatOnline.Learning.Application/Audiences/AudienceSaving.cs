using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Audiences;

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
    AuditedChange changes,
    AuditLines lines)
{
    public async Task<Result<AudienceSaved>> SaveAsync(Guid sipatId, IReadOnlyList<AudienceTarget>? targets, CancellationToken cancellationToken)
    {
        // theirs, and not ended: one that ended is for whom it was
        var company = await training.FindAsync(sipatId, changes: true, cancellationToken);
        if (!company.IsSuccess) return company.Error;

        var wanted = AudienceRules.Tidy(targets);
        // no group at all is the whole company, which is not a coordinator's to choose
        if (!(await companyReach.CurrentAsync(cancellationToken)).Owns(new TrainingAudience(wanted))) return AudienceErrors.OutOfReach;

        return await changes.RunAsync(
            async token =>
            {
                // read once it is held: who is publishing it, or changing its audience, finishes first, and what they left is
                // what this change starts from
                if (await training.HoldAsync(company.Value, sipatId, token) is { } gone) return gone;
                var before = (await audiences.OfAsync(company.Value, [sipatId], token))[sipatId];
                if (await check.RefuseAsync(company.Value, wanted, before, token) is { } refused) return refused;
                var changed = await audiences.ReplaceAsync(company.Value, sipatId, wanted, token);
                return Result<AudienceSaved>.Success(new AudienceSaved(company.Value, new AudienceView(wanted), before, changed));
            },
            saved => saved.Changed ? [lines.Here("sipats.audience_changed", "sipat_event", sipatId)] : [],
            cancellationToken);
    }
}
