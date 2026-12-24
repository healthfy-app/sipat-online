using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Everyone waiting who is on the HR list as they said, for "approve all": the ids, in the order they came. Nobody without a list.</summary>
public sealed class ListCleanSignups(CompanyPeopleAccess people, SignupAlerts alerts) : IUseCase<ListCleanSignupsQuery, IReadOnlyList<Guid>>
{
    public async Task<Result<IReadOnlyList<Guid>>> HandleAsync(ListCleanSignupsQuery query, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        var (tenant, reach, _) = manager.Value;
        var names = await alerts.NamesAsync(tenant, reach, cancellationToken);
        return Result<IReadOnlyList<Guid>>.Success(
            await alerts.CleanAsync(tenant, names, new SignupSearch(reach.Narrow(query.Scope), query.LinkId), cancellationToken));
    }
}
