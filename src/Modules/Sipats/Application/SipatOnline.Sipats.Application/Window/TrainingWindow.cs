using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Sipats.Application.Window;

/// <summary>The window of the trainings, from the company's last open day and from who is asking.</summary>
public sealed class TrainingWindow(ICompanyAccessReader companies, ICurrentActor actor, TimeProvider clock) : ITrainingWindow
{
    public Task<TrainingFreeze> FreezeAsync(CancellationToken cancellationToken) =>
        actor.IsInRole(PlatformRoles.PlatformOperator) ? Task.FromResult(TrainingFreeze.None) : ParticipantsFreezeAsync(cancellationToken);

    public async Task<TrainingFreeze> ParticipantsFreezeAsync(CancellationToken cancellationToken)
    {
        var access = await companies.CurrentAsync(cancellationToken);
        return access.HasTerm ? new TrainingFreeze(true, CompanyAccess.EndedBy(clock.GetUtcNow())) : TrainingFreeze.None;
    }

    public async Task<DomainError?> RefuseFrozenAsync(DateTimeOffset endsAt, CancellationToken cancellationToken)
    {
        if (actor.IsInRole(PlatformRoles.PlatformOperator)) return null;
        var access = await companies.CurrentAsync(cancellationToken);
        return access.Freezes(endsAt, clock.GetUtcNow()) ? TrainingWindowErrors.Ended : null;
    }

    public async Task<DomainError?> RefuseEndAsync(DateTimeOffset endsAt, CancellationToken cancellationToken)
    {
        if (actor.IsInRole(PlatformRoles.PlatformOperator)) return null;
        var access = await companies.CurrentAsync(cancellationToken);
        return access.AllowsEnd(endsAt) ? null : TrainingWindowErrors.AfterAccess(access.Until!.Value);
    }
}
