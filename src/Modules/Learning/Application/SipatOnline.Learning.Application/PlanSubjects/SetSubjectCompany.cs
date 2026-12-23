using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Application.PlanSubjects;

/// <summary>
/// The operation makes an assunto belong to one company (its internal videos: only that company sees it, and only on
/// Diamante), or gives it back to everyone.
/// </summary>
public sealed class SetSubjectCompany(
    CatalogAccess access, ICourseReads courses, ICompanyDirectory companies, IPlanSubjectStore subjects, AuditedChange changes)
    : IUseCase<SetSubjectCompanyCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(SetSubjectCompanyCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (!await courses.ExistsAsync(command.CourseId, cancellationToken)) return PlanSubjectErrors.SubjectNotFound;
        if (command.CompanyId is { } company && !await companies.AllExistAsync([company], cancellationToken)) return PlanSubjectErrors.CompanyNotFound;

        return await changes.RunAsync(
            async token =>
            {
                await subjects.SetOwnerAsync(command.CourseId, command.CompanyId, token);
                return Done.Success;
            },
            _ => Line(command),
            cancellationToken);
    }

    /// <summary>The line shows in the history of the company it is given to.</summary>
    private AuditRecord Line(SetSubjectCompanyCommand command)
    {
        var line = access.Line("plan.subject.company.changed", "course", command.CourseId);
        return line with { TenantId = command.CompanyId is { } owner ? new TenantId(owner) : null };
    }
}
