using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Tenancy.Application.Partners.Trainings;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>What the pages of a partner read about its companies, one line per company (or per training, or per person).</summary>
public interface IPartnerReports
{
    /// <summary>The companies linked to the partner: what every page of many companies is kept to.</summary>
    Task<IReadOnlyList<Guid>> CompanyIdsAsync(Guid partnerId, CancellationToken cancellationToken);

    /// <summary>Every published training of its companies, the newest first, with who received it and who finished.</summary>
    Task<IReadOnlyList<PartnerTrainingLine>> TrainingsAsync(Guid partnerId, CancellationToken cancellationToken);

    /// <summary>The people one of those two numbers of a training counts, a page at a time.</summary>
    Task<Page<PartnerTrainingPerson>> TrainingPeopleAsync(Guid partnerId, PartnerTrainingPeopleQuery query, CancellationToken cancellationToken);

    /// <summary>The people of its companies, a page at a time.</summary>
    Task<PartnerPeoplePage> PeopleAsync(Guid partnerId, PartnerPeopleQuery query, CancellationToken cancellationToken);
}
