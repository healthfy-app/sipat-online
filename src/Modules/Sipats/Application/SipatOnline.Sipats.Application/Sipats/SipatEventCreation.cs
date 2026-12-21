using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>
/// Who a new training is for, decided before it is added: a training is never born for everyone by accident, and a
/// coordinator makes one only for their own units. The store then adds the training and its groups in the same save.
/// </summary>
public sealed class SipatEventCreation(ISipatEventStore store, ISipatEventAudiences audiences, ICompanyReach companyReach)
{
    /// <summary>Adds the training with who it is for; a refused audience adds nothing.</summary>
    public async Task<Result<Done>> AddAsync(SipatEvent training, SipatEventAudience asked, CancellationToken cancellationToken)
    {
        var targets = await TargetsAsync(training.TenantId, asked, cancellationToken);
        if (!targets.IsSuccess) return targets.Error;

        // a coordinator makes it for their own units: the whole company (no group at all) is not theirs to choose
        var units = targets.Value.Select(target => target.UnitId).ToArray();
        if (!(await companyReach.CurrentAsync(cancellationToken)).Owns(units)) return SipatsErrors.AudienceOutOfReach;

        await store.AddAsync(training, targets.Value, cancellationToken);
        return Done.Success;
    }

    private async Task<Result<IReadOnlyList<SipatEventTarget>>> TargetsAsync(TenantId company, SipatEventAudience asked, CancellationToken cancellationToken)
    {
        if (asked.Targets is { } named)
        {
            var wanted = audiences.Tidy(named);
            // groups that name nothing are not the whole company said out loud
            if (named.Count > 0 && wanted.Count == 0) return SipatsErrors.AudienceRequired;
            return await audiences.RefuseAsync(company, wanted, cancellationToken) is { } refused
                ? refused
                : Result<IReadOnlyList<SipatEventTarget>>.Success(wanted);
        }

        // as the other training is, a unit put away since included
        if (asked.SameAs is { } source) return await audiences.OfTrainingAsync(company, source, cancellationToken);

        // nothing said is the whole company only where there is no unit to choose
        return await audiences.CompanyHasUnitsAsync(cancellationToken)
            ? SipatsErrors.AudienceRequired
            : Result<IReadOnlyList<SipatEventTarget>>.Success([]);
    }
}
