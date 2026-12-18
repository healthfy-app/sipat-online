using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application.Plans;

/// <summary>
/// The window of the company's trainings: one that ended stays as it was, so the proof of an old SIPAT never changes, and
/// none ends after the company's last open day. A company with no term and the operation are never refused. Every door
/// that changes a training asks here.
/// </summary>
public sealed class TrainingWindow(ICompanyAccessReader companies, ICurrentActor actor, TimeProvider clock)
{
    /// <summary>Why a training that ends at <paramref name="endsAt"/> may not change now, or null.</summary>
    public async Task<DomainError?> RefuseChangeAsync(DateTimeOffset endsAt, CancellationToken cancellationToken)
    {
        if (actor.IsInRole(PlatformRoles.PlatformOperator)) return null;
        var access = await companies.CurrentAsync(cancellationToken);
        return access.Freezes(endsAt, clock.GetUtcNow()) ? TrainingWindowErrors.Ended : null;
    }

    /// <summary>Why a training may not end at <paramref name="endsAt"/>, or null.</summary>
    public async Task<DomainError?> RefuseEndAsync(DateTimeOffset endsAt, CancellationToken cancellationToken)
    {
        if (actor.IsInRole(PlatformRoles.PlatformOperator)) return null;
        var access = await companies.CurrentAsync(cancellationToken);
        return access.AllowsEnd(endsAt) ? null : TrainingWindowErrors.AfterAccess(access.Until!.Value);
    }
}
