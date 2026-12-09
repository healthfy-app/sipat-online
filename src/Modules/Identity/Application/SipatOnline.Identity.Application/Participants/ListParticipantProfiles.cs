using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Participants;

/// <summary>The profiles of the participants of the company, or of the units (or of who has none) asked for, within the reach of whoever asks.</summary>
public sealed class ListParticipantProfiles(UserAccess access, IParticipantProfileQueries queries)
    : IUseCase<ListParticipantProfilesQuery, IReadOnlyList<ParticipantProfile>>
{
    public async Task<Result<IReadOnlyList<ParticipantProfile>>> HandleAsync(
        ListParticipantProfilesQuery query,
        CancellationToken cancellationToken)
    {
        var company = access.Company();
        if (!company.IsSuccess) return Result<IReadOnlyList<ParticipantProfile>>.Failure(company.Error);
        var reach = await access.ReachAsync(cancellationToken);
        if (!reach.Manages) return Result<IReadOnlyList<ParticipantProfile>>.Failure(IdentityErrors.CannotListParticipants);
        var scope = reach.Narrow(PeopleScope.Asked(query.UnitId, query.Unplaced));
        return Result<IReadOnlyList<ParticipantProfile>>.Success(await queries.ProfilesAsync(company.Value, scope, cancellationToken));
    }
}
