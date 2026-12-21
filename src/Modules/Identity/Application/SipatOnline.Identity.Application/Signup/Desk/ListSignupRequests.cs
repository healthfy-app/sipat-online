using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>
/// The people waiting to be let in, for the administration of the company (or the operation inside it) to decide. A
/// coordinator sees who said they are of their units; who is of none of them, or said none, they never see.
/// </summary>
public sealed class ListSignupRequests(CompanyPeopleAccess people, ISignupQueueQueries queue, SignupAlerts alerts) : IUseCase<ListSignupRequestsQuery, SignupQueue>
{
    public const int PageSize = 60;

    public async Task<Result<SignupQueue>> HandleAsync(ListSignupRequestsQuery query, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<SignupQueue>.Failure(manager.Error);
        var (tenantId, reach, _) = manager.Value;
        var tenant = tenantId.Value;
        var term = string.IsNullOrWhiteSpace(query.Search) ? null : ProfileText.CatalogKey(query.Search);
        var scope = reach.Narrow(query.Scope);
        var offset = Math.Max(0, query.Offset);
        var listed = await queue.HasRosterAsync(tenant, cancellationToken);
        // the pictures stay out of the list: each is asked for by its own address. With an HR list, what tells an alert is
        // read for all of them, for how many are clean; without one nobody is clean, and only the page is read
        IReadOnlyList<SignupQueueRow> page;
        IReadOnlyDictionary<Guid, SignupAlert> found;
        int total, clean;
        if (listed)
        {
            var all = await queue.PendingAsync(tenant, scope, query.LinkId, term, cancellationToken);
            found = await alerts.ReadAsync(tenant, reach, listed, all.Select(SignupAsking.Of).ToArray(), cancellationToken);
            page = all.Skip(offset).Take(PageSize).ToArray();
            total = all.Count;
            clean = all.Count(item => found[item.Id].Alerts.Count == 0);
        }
        else
        {
            total = await queue.PendingCountAsync(tenant, scope, query.LinkId, term, cancellationToken);
            page = offset < total ? await queue.PendingPageAsync(tenant, scope, query.LinkId, term, offset, PageSize, cancellationToken) : [];
            found = await alerts.ReadAsync(tenant, reach, listed, page.Select(SignupAsking.Of).ToArray(), cancellationToken);
            clean = 0;
        }

        var door = await queue.DoorIdAsync(tenant, cancellationToken);
        var places = await queue.PlaceNamesAsync(tenant, page.Select(item => item.UnitId).OfType<Guid>().Distinct().ToArray(),
            page.Select(item => item.SectorId).OfType<Guid>().Distinct().ToArray(), cancellationToken);
        return Result<SignupQueue>.Success(new SignupQueue(page.Select(item => new SignupWaiting(item.Id, item.Name, item.Registration, item.Email, item.Phone,
                item.UnitId, item.UnitId is { } unit ? places.Units.GetValueOrDefault(unit) : null, item.SectorId,
                item.SectorId is { } sector ? places.Sectors.GetValueOrDefault(sector) : null,
                item.Login, item.LinkName, item.CreatedAt, item.PictureVersion is null ? null : $"/api/signup/pictures/{item.Id:D}?v={item.PictureVersion}",
                found[item.Id].Alerts, found[item.Id].ListName, item.LinkId is not null && item.LinkId == door)).ToArray(),
            total, clean, listed));
    }
}
