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
        var (tenant, reach, _) = manager.Value;
        var term = string.IsNullOrWhiteSpace(query.Search) ? null : ProfileText.CatalogKey(query.Search);
        var search = new SignupSearch(reach.Narrow(query.Scope), query.LinkId, term);
        var listed = await queue.HasRosterAsync(tenant, cancellationToken);
        // the pictures stay out of the list: each is asked for by its own address
        var (total, page) = await queue.PendingAsync(tenant, search, Math.Max(0, query.Offset), PageSize, cancellationToken);
        if (total == 0) return Result<SignupQueue>.Success(new SignupQueue([], 0, 0, listed));

        var names = await alerts.NamesAsync(tenant, reach, cancellationToken);
        var found = await alerts.ReadAsync(tenant, reach, names, listed, page.Select(SignupAsking.Of).ToArray(), cancellationToken);
        var clean = listed ? (await alerts.CleanAsync(tenant, names, search, cancellationToken)).Count : 0;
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
