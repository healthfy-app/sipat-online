using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Everyone waiting who is on the HR list as they said, for "approve all": the ids, in the order they came. Nobody without a list.</summary>
public sealed class ListCleanSignups(CompanyPeopleAccess people, ISignupQueueQueries queue, SignupAlerts alerts) : IUseCase<ListCleanSignupsQuery, IReadOnlyList<Guid>>
{
    public async Task<Result<IReadOnlyList<Guid>>> HandleAsync(ListCleanSignupsQuery query, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<IReadOnlyList<Guid>>.Failure(manager.Error);
        var (tenantId, reach, _) = manager.Value;
        var tenant = tenantId.Value;
        if (!await queue.HasRosterAsync(tenant, cancellationToken)) return Result<IReadOnlyList<Guid>>.Success([]);
        var all = (await queue.PendingAsync(tenant, reach.Narrow(query.Scope), query.LinkId, null, 0, null, cancellationToken)).Rows.Select(SignupAsking.Of).ToArray();
        var found = await alerts.ReadAsync(tenant, reach, true, all, cancellationToken);
        return Result<IReadOnlyList<Guid>>.Success(all.Where(item => found[item.Id].Alerts.Count == 0).Select(item => item.Id).ToArray());
    }
}
