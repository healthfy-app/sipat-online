using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Engagement.Domain.Text;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>How the help is read: a request with its conversation, a page of a list, the search and the order of the lists.</summary>
public sealed class HelpReading(PlatformDbContext db)
{
    public async Task<HelpThread> ThreadAsync(HelpRequest request, HelpReader reader, CancellationToken token)
    {
        var messages = await db.HelpMessages.AsNoTracking().Where(item => item.RequestId == request.Id).OrderBy(item => item.Id).ToListAsync(token);
        var people = await PeopleAsync(messages.Select(item => item.AuthorId).Append(request.RequesterId), token);
        var requester = people.GetValueOrDefault(request.RequesterId);
        var origin = reader.SeesTies && request.OriginId is { } originId
            ? await ReferenceAsync(db.HelpRequests.AsNoTracking().Where(item => item.Id == originId), token) : null;
        var support = reader.SeesTies && !request.ToOperation
            ? await ReferenceAsync(db.HelpRequests.AsNoTracking().Where(item => item.OriginId == request.Id && item.ToOperation).OrderByDescending(item => item.Id).Take(1), token) : null;
        var company = reader.Operation ? (await CompanyNamesAsync([request.TenantId], token)).GetValueOrDefault(request.TenantId) : null;
        return new HelpThread(request.Id, request.Subject, HelpNames.Of(request.Status), request.ToOperation, reader.Asking, reader.CanAnswer, request.OpenedAt,
            request.WaitingSince, requester?.Name ?? HelpNames.Unknown, requester?.Picture, requester?.Unit, requester?.Sector, company, request.TenantId, request.Page, request.Device,
            origin, support, reader.Operation ? request.ArticleId : null, messages.Select(item =>
            {
                var author = people.GetValueOrDefault(item.AuthorId);
                return item.Side == HelpSide.Operation
                    ? new HelpMessage(item.Id, HelpNames.Of(item.Side), SpeakerNames.Operation, null, item.AuthorId == reader.User, item.Body, item.SentAt, reader.Operation ? author?.Name : null)
                    : new HelpMessage(item.Id, HelpNames.Of(item.Side), author?.Name ?? HelpNames.Unknown, author?.Picture, item.AuthorId == reader.User, item.Body, item.SentAt, null);
            }).ToArray());
    }

    /// <summary>The page of a list that starts at <paramref name="offset"/>, as it is read. <paramref name="companies"/>: with the name of each one's company.</summary>
    public async Task<HelpRows> RowsAsync(IQueryable<HelpRequestEntity> requests, int offset, bool companies, CancellationToken token)
    {
        var found = await requests.Skip(Math.Max(0, offset)).Take(HelpLimits.PageSize + 1).ToListAsync(token);
        var page = found.Take(HelpLimits.PageSize).ToArray();
        var people = await PeopleAsync(page.Select(item => item.RequesterId), token);
        var names = companies ? await CompanyNamesAsync(page.Select(item => item.TenantId), token) : [];
        return new HelpRows(page.Select(item =>
        {
            var requester = people.GetValueOrDefault(item.RequesterId);
            return new HelpRow(item.Id, item.Subject, HelpNames.Of(item.Status), item.Excerpt, requester?.Name ?? HelpNames.Unknown, requester?.Picture, requester?.Unit,
                names.GetValueOrDefault(item.TenantId), item.TenantId, item.ToOperation, item.OpenedAt, item.LastMessageAt, item.WaitingSince, item.LastAnswerId > item.RequesterReadId);
        }).ToArray(), found.Count > HelpLimits.PageSize);
    }

    private Task<Dictionary<Guid, string>> CompanyNamesAsync(IEnumerable<Guid> ids, CancellationToken token)
    {
        var asked = ids.Distinct().ToArray();
        return db.Tenants.Where(company => asked.Contains(company.Id)).NamesAsync(token);
    }

    private sealed record Person(string Name, string? Picture, string? Unit, string? Sector);

    private async Task<Dictionary<Guid, Person>> PeopleAsync(IEnumerable<Guid> ids, CancellationToken token)
    {
        var asked = ids.Distinct().ToArray();
        if (asked.Length == 0) return [];
        return (await db.Users.AsNoTracking().Where(user => asked.Contains(user.Id)).Select(user => new
        {
            user.Id,
            user.DisplayName,
            Unit = db.CompanyUnits.Where(unit => unit.Id == user.UnitId).Select(unit => unit.Name).FirstOrDefault(),
            Sector = db.CompanySectors.Where(sector => sector.Id == user.SectorId).Select(sector => sector.Name).FirstOrDefault(),
            Picture = db.UserPictures.Where(picture => picture.UserId == user.Id).Select(picture => picture.Version).FirstOrDefault()
        }).ToListAsync(token)).ToDictionary(user => user.Id,
            user => new Person(user.DisplayName, user.Picture is null ? null : UserPictureEntity.Link(user.Id, user.Picture), user.Unit, user.Sector));
    }

    private async Task<HelpReference?> ReferenceAsync(IQueryable<HelpRequestEntity> request, CancellationToken token)
    {
        var found = await request.Select(item => new
        {
            item.Id,
            item.Subject,
            item.Excerpt,
            item.Status,
            Requester = db.Users.Where(user => user.Id == item.RequesterId).Select(user => user.DisplayName).FirstOrDefault()
        }).SingleOrDefaultAsync(token);
        return found is null ? null : new HelpReference(found.Id, found.Requester ?? HelpNames.Unknown, found.Subject, found.Excerpt, HelpNames.Of(found.Status));
    }
}
