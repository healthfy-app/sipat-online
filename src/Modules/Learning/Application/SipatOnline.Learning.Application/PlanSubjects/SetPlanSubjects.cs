using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.PlanSubjects;

/// <summary>The operation decides which assuntos of the catalog a plan cannot use.</summary>
public sealed class SetPlanSubjects(CatalogAccess access, IPlanSubjectStore subjects, AuditedChange changes) : IUseCase<SetPlanSubjectsCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(SetPlanSubjectsCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (!PlanCatalog.TryParse(command.Plan, out var plan)) return PlanSubjectErrors.PlanInvalid;

        return await changes.RunAsync(
            async token =>
            {
                await subjects.SetExcludedAsync(plan, (command.ExcludedCourseIds ?? []).ToHashSet(), token);
                return Done.Success;
            },
            _ => access.Line("plan.subjects.changed", "plan", plan.ToString()),
            cancellationToken);
    }
}
