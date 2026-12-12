using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application;

/// <summary>Who is acting on the days: an administrator of the whole company, or a participant, always within the company of the address.</summary>
public sealed class LearningActor(ITenantContext tenantContext, ICurrentActor currentActor)
{
    /// <summary>The old way of making a day by day, which no screen uses any more: of who reaches the whole company.</summary>
    public Result<TenantId> Administrator() =>
        currentActor.IsInRole(PlatformRoles.PlatformOperator) || currentActor.IsInRole(PlatformRoles.ClientAdmin)
            ? Company()
            : Result<TenantId>.Failure(LearningErrors.NotAdministrator);

    public Result<LearningParticipant> Participant()
    {
        if (!currentActor.IsInRole(PlatformRoles.Participant))
        {
            return Result<LearningParticipant>.Failure(LearningErrors.NotParticipant);
        }

        if (!Guid.TryParse(currentActor.UserId, out var participantId) || participantId == Guid.Empty)
        {
            return Result<LearningParticipant>.Failure(LearningErrors.ParticipantUnknown);
        }

        var company = Company();
        return company.IsSuccess
            ? Result<LearningParticipant>.Success(new LearningParticipant(participantId, company.Value))
            : Result<LearningParticipant>.Failure(company.Error);
    }

    public Result<TenantId> Company() =>
        tenantContext.CurrentTenantId is { IsEmpty: false } tenantId
            ? Result<TenantId>.Success(tenantId)
            : Result<TenantId>.Failure(LearningErrors.TenantRequired);

    /// <summary>The administrator who is acting, for the audit.</summary>
    public string AdministratorId => string.IsNullOrWhiteSpace(currentActor.UserId)
        ? throw new InvalidOperationException("The authenticated administrator identity is unavailable.")
        : currentActor.UserId;
}
