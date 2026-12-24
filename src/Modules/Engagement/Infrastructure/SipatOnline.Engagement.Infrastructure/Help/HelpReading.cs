using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Application.Help.Lists;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Identity.Contracts;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>How the help is read: a request with its conversation, and a page of a list. What is not shown to who reads is not read.</summary>
public sealed class HelpReading(PlatformDbContext db)
{
    public async Task<HelpThread> ThreadAsync(HelpRequest request, HelpReader reader, CancellationToken token)
    {
        var said = await db.HelpMessages.AsNoTracking().Where(item => item.RequestId == request.Id).OrderBy(item => item.Id).ToListAsync(token);
        var people = await PeopleAsync(said.Select(item => item.AuthorId).Append(request.RequesterId), token);
        var origin = reader.SeesTies && request.OriginId is { } originId
            ? await TieAsync(db.HelpRequests.AsNoTracking().Where(item => item.Id == originId), token) : null;
        var support = reader.SeesTies && !request.ToOperation
            ? await TieAsync(db.HelpRequests.AsNoTracking().Where(item => item.OriginId == request.Id && item.ToOperation).OrderByDescending(item => item.Id).Take(1), token) : null;
        var company = reader.Operation ? (await CompanyNamesAsync([request.TenantId], token)).GetValueOrDefault(request.TenantId) : null;
        return HelpThreadView.Of(request, reader, new HelpThreadRows(said.Select(HelpRequestRows.ToDomain).ToArray(), people, origin, support, company));
    }

    /// <summary>The page of a list that starts at <paramref name="offset"/>, as it is read. <paramref name="companies"/>: with the name of each one's company.</summary>
    public async Task<HelpRows> RowsAsync(IQueryable<HelpRequestEntity> requests, int offset, bool companies, CancellationToken token)
    {
        var found = await requests.Skip(Math.Max(0, offset)).Take(HelpLimits.PageSize + 1).ToListAsync(token);
        var page = found.Take(HelpLimits.PageSize).Select(HelpRequestRows.ToDomain).ToArray();
        var people = await PeopleAsync(page.Select(item => item.RequesterId), token);
        var names = companies ? await CompanyNamesAsync(page.Select(item => item.TenantId), token) : [];
        return new HelpRows(page.Select(item => HelpRowView.Of(item, people.GetValueOrDefault(item.RequesterId), names.GetValueOrDefault(item.TenantId))).ToArray(),
            found.Count > HelpLimits.PageSize);
    }

    private Task<Dictionary<Guid, string>> CompanyNamesAsync(IEnumerable<Guid> ids, CancellationToken token)
    {
        var asked = ids.Distinct().ToArray();
        return db.Tenants.Where(company => asked.Contains(company.Id)).NamesAsync(token);
    }

    private async Task<Dictionary<Guid, HelpPerson>> PeopleAsync(IEnumerable<Guid> ids, CancellationToken token)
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
            user => new HelpPerson(user.DisplayName, ProfilePictureAddress.Of(user.Id, user.Picture), user.Unit, user.Sector));
    }

    private async Task<HelpReference?> TieAsync(IQueryable<HelpRequestEntity> request, CancellationToken token)
    {
        var found = await request.Select(item => new
        {
            item.Id,
            item.Subject,
            item.Excerpt,
            item.Status,
            Requester = db.Users.Where(user => user.Id == item.RequesterId).Select(user => user.DisplayName).FirstOrDefault()
        }).SingleOrDefaultAsync(token);
        return found is null ? null : HelpThreadView.Tie(found.Id, found.Requester, found.Subject, found.Excerpt, found.Status);
    }
}
