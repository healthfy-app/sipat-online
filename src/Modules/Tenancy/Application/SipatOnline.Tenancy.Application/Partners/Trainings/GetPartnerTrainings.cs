using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Partners.Trainings;

/// <summary>The trainings of the partner's companies in one list, with how far their people went; editing is inside each company.</summary>
public sealed class GetPartnerTrainings(PartnerReach reach, IPartnerReports reports) : IUseCase<PartnerTrainingsQuery, IReadOnlyList<PartnerTrainingLine>>
{
    public async Task<Result<IReadOnlyList<PartnerTrainingLine>>> HandleAsync(PartnerTrainingsQuery query, CancellationToken cancellationToken)
    {
        var partner = reach.Partner();
        return partner.IsSuccess
            ? Result<IReadOnlyList<PartnerTrainingLine>>.Success(await reports.TrainingsAsync(partner.Value, cancellationToken))
            : Result<IReadOnlyList<PartnerTrainingLine>>.Failure(partner.Error);
    }
}
