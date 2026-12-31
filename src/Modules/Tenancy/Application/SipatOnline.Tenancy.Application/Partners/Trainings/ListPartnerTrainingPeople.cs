using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Partners.Trainings;

/// <summary>Who received, or who finished, a training of one of the partner's companies; nobody is in one of another company.</summary>
public sealed class ListPartnerTrainingPeople(PartnerReach reach, IPartnerReports reports) : IUseCase<PartnerTrainingPeopleQuery, Page<PartnerTrainingPerson>>
{
    public async Task<Result<Page<PartnerTrainingPerson>>> HandleAsync(PartnerTrainingPeopleQuery query, CancellationToken cancellationToken)
    {
        var partner = reach.Partner();
        return partner.IsSuccess
            ? Result<Page<PartnerTrainingPerson>>.Success(await reports.TrainingPeopleAsync(partner.Value, query, cancellationToken))
            : partner.Error;
    }
}
