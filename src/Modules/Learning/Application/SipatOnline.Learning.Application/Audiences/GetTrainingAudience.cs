using SipatOnline.Learning.Domain.Audiences;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>The groups of a training, as whoever asks may read them (a coordinator, their own units).</summary>
public sealed class GetTrainingAudience(AudienceTraining training, ITrainingAudiences audiences, ICompanyReach companyReach)
    : IUseCase<TrainingAudienceQuery, AudienceView>
{
    public async Task<Result<AudienceView>> HandleAsync(TrainingAudienceQuery query, CancellationToken cancellationToken)
    {
        var company = await training.FindAsync(query.SipatId, changes: false, cancellationToken);
        if (!company.IsSuccess) return company.Error;
        var audience = (await audiences.OfAsync(company.Value, [query.SipatId], cancellationToken))[query.SipatId];
        return Result<AudienceView>.Success(new AudienceView((await companyReach.CurrentAsync(cancellationToken)).Read(audience.Targets)));
    }
}
