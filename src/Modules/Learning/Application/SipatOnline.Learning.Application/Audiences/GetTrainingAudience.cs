using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>The groups of a training, as whoever asks may read them (a coordinator, their own units).</summary>
public sealed class GetTrainingAudience(AudienceTraining training, ITrainingAudiences audiences, ICompanyReach companyReach)
    : IUseCase<Guid, AudienceView>
{
    public async Task<Result<AudienceView>> HandleAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        var company = await training.FindAsync(sipatId, changes: false, cancellationToken);
        if (!company.IsSuccess) return Result<AudienceView>.Failure(company.Error);
        var audience = (await audiences.OfAsync(company.Value, [sipatId], cancellationToken))[sipatId];
        return Result<AudienceView>.Success(new AudienceView((await companyReach.CurrentAsync(cancellationToken)).Read(audience.Targets)));
    }
}
