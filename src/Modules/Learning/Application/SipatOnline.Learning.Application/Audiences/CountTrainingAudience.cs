using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>How many people an audience reaches, before it is saved. A coordinator counts only their own people.</summary>
public sealed class CountTrainingAudience(AudienceTraining training, ITrainingAudiences audiences, ICompanyReach companyReach)
    : IUseCase<AudienceCountQuery, AudienceCount>
{
    public async Task<Result<AudienceCount>> HandleAsync(AudienceCountQuery query, CancellationToken cancellationToken)
    {
        var company = training.Company();
        if (!company.IsSuccess) return company.Error;
        var audience = new TrainingAudience(AudienceRules.Tidy(query.Targets));
        var reach = await companyReach.CurrentAsync(cancellationToken);
        // a coordinator counts only their own people, whatever the training reaches beyond them
        var people = await audiences.PeopleAsync(company.Value, reach.Narrow(PeopleScope.Everyone), cancellationToken);
        return Result<AudienceCount>.Success(AudienceRules.Count(audience, people));
    }
}
