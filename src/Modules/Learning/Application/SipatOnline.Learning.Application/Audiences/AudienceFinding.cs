using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>
/// The people of the company that an audience being chosen finds. A coordinator finds only their own, whatever the training
/// reaches beyond them.
/// </summary>
public sealed class AudienceFinding(ITrainingAudiences audiences, ICompanyReach companyReach)
{
    public async Task<AudiencePeople> InAsync(Guid companyId, IReadOnlyList<AudienceTarget>? targets, CancellationToken cancellationToken)
    {
        var reach = await companyReach.CurrentAsync(cancellationToken);
        var people = await audiences.PeopleAsync(companyId, reach.Narrow(PeopleScope.Everyone), cancellationToken);
        return AudiencePeople.Of(new TrainingAudience(AudienceRules.Tidy(targets)), people);
    }
}
