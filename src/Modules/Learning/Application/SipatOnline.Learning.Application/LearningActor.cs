using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application;

/// <summary>Who is acting on the days: a participant, or whoever is signed in, always within the company of the address.</summary>
public sealed class LearningActor(ITenantContext tenantContext, ICurrentActor currentActor)
{
    public Result<LearningParticipant> Participant() =>
        currentActor.IsInRole(PlatformRoles.Participant) ? Person() : LearningErrors.NotParticipant;

    /// <summary>Whoever is signed in, whatever they are in the company of the address: for what is of the person themselves.</summary>
    public Result<LearningParticipant> Person()
    {
        if (!Guid.TryParse(currentActor.UserId, out var id) || id == Guid.Empty) return LearningErrors.ParticipantUnknown;
        var company = Company();
        return company.IsSuccess ? Result<LearningParticipant>.Success(new LearningParticipant(id, company.Value)) : company.Error;
    }

    public Result<TenantId> Company() => tenantContext.Company();

    /// <summary>The company the operation is in, to look at its days as the participants have them.</summary>
    public Result<TenantId> ObservedCompany() =>
        currentActor.IsInRole(PlatformRoles.PlatformOperator) ? Company() : LearningErrors.OperationOnly;

    /// <summary>The administrator who is acting, for the audit.</summary>
    public string AdministratorId => string.IsNullOrWhiteSpace(currentActor.UserId)
        ? throw new InvalidOperationException("The authenticated administrator identity is unavailable.")
        : currentActor.UserId;
}
