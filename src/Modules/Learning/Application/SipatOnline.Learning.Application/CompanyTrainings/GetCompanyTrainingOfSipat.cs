using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>The same, from the training the administrator has open: its pages know the training, not its content's id.</summary>
public sealed class GetCompanyTrainingOfSipat(
    ITenantContext tenant, ICompanyTrainings trainings, IUseCase<CompanyTrainingQuery, CompanyTrainingContent> open)
    : IUseCase<CompanyTrainingOfSipatQuery, CompanyTrainingContent>
{
    public async Task<Result<CompanyTrainingContent>> HandleAsync(CompanyTrainingOfSipatQuery query, CancellationToken cancellationToken) =>
        tenant.CurrentTenantId is { IsEmpty: false } company &&
            await trainings.CourseOfAsync(company.Value, query.SipatId, cancellationToken) is { } courseId
            ? await open.HandleAsync(new CompanyTrainingQuery(courseId), cancellationToken)
            : ProgramErrors.NotFound;
}
