using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.CompanyTrainings;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>
/// The door of the video editor to a company's own training: the same editor the operation has in Conteúdo, opened to the
/// company's administrator inside what its plan allows, and to a coordinator in what is only of their units. The training
/// has to be one whoever asks sees and, to change it, theirs and not ended (<see cref="ITrainingWindow"/>), and the plan has
/// to allow what is asked. On success the request may do that one thing, on this training alone; to see it grants nothing.
/// </summary>
public sealed class CompanyTrainingDoor(
    ITenantContext tenant, ICurrentActor actor, ICompanyPlans plans, ICompanyTrainings trainings, ITrainingWindow window, CatalogAccessGrant grant)
{
    public async Task<Result<OpenTraining>> EnterAsync(Guid courseId, TrainingNeed need, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { IsEmpty: false } company) return LearningErrors.TenantRequired;
        if (await trainings.OfCourseAsync(company.Value, courseId, cancellationToken) is not { } training) return ProgramErrors.NotFound;

        var plan = await plans.CurrentAsync(cancellationToken);
        var access = TrainingAccess.Of(plan, actor.IsInRole(PlatformRoles.PlatformOperator), training.Own);
        if (PermissionOf(need) is { } permission)
        {
            if (access.Refuse(need) is { } refused) return refused;
            if (await window.RefuseFrozenAsync(training.EndsAt, cancellationToken) is { } ended) return ended;
            grant.Grant(permission, courseId);
        }

        return Result<OpenTraining>.Success(new OpenTraining(training, access));
    }

    /// <summary>What the catalog asks for to do it; nothing, to see it.</summary>
    private static CatalogPermission? PermissionOf(TrainingNeed need) => need switch
    {
        TrainingNeed.EditDetails => CatalogPermission.TrainingDetails,
        TrainingNeed.EditGrid => CatalogPermission.TrainingGrid,
        TrainingNeed.EditActivities => CatalogPermission.TrainingActivities,
        _ => null
    };
}
