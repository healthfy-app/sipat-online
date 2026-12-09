using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>How the help is read: a request with its conversation, a page of a list, the search and the order of the lists.</summary>
public sealed class HelpReading(PlatformDbContext db)
{
    public async Task<HelpThread> ThreadAsync(HelpRequestEntity request, HelpReader reader, CancellationToken token)
    {
        var messages = await db.HelpMessages.AsNoTracking().Where(item => item.RequestId == request.Id).OrderBy(item => item.Id).ToListAsync(token);
        var people = await PeopleAsync(messages.Select(item => item.AuthorId).Append(request.RequesterId), token);
        var requester = people.GetValueOrDefault(request.RequesterId);
        var origin = reader.SeesTies && request.OriginId is { } originId
            ? await ReferenceAsync(db.HelpRequests.AsNoTracking().Where(item => item.Id == originId), token) : null;
        var support = reader.SeesTies && !request.ToOperation
            ? await ReferenceAsync(db.HelpRequests.AsNoTracking().Where(item => item.OriginId == request.Id && item.ToOperation).OrderByDescending(item => item.Id).Take(1), token) : null;
        var company = reader.Operation ? await db.Tenants.AsNoTracking().Where(item => item.Id == request.TenantId).Select(item => item.Name).SingleOrDefaultAsync(token) : null;
        return new HelpThread(request.Id, request.Subject, HelpNames.Of(request.Status), request.ToOperation, reader.Asking, reader.CanAnswer, request.OpenedAt,
            request.WaitingSince, requester?.Name ?? HelpNames.Unknown, requester?.Picture, requester?.Unit, requester?.Sector, company, request.TenantId, request.Page, request.Device,
            origin, support, reader.Operation ? request.ArticleId : null, messages.Select(item =>
            {
                var author = people.GetValueOrDefault(item.AuthorId);
                return item.Side == HelpSide.Operation
                    ? new HelpMessage(item.Id, HelpNames.Of(item.Side), ChatService.OperationName, null, item.AuthorId == reader.User, item.Body, item.SentAt, reader.Operation ? author?.Name : null)
                    : new HelpMessage(item.Id, HelpNames.Of(item.Side), author?.Name ?? HelpNames.Unknown, author?.Picture, item.AuthorId == reader.User, item.Body, item.SentAt, null);
            }).ToArray());
    }

    /// <summary>The page of a list that starts at <paramref name="offset"/>, as it is read. <paramref name="companies"/>: with the name of each one's company.</summary>
    public async Task<HelpRows> RowsAsync(IQueryable<HelpRequestEntity> requests, int offset, bool companies, CancellationToken token)
    {
        var found = await requests.Skip(Math.Max(0, offset)).Take(HelpRules.PageSize + 1).ToListAsync(token);
        var page = found.Take(HelpRules.PageSize).ToArray();
        var people = await PeopleAsync(page.Select(item => item.RequesterId), token);
        var tenants = page.Select(item => item.TenantId).Distinct().ToArray();
        var names = companies ? await db.Tenants.AsNoTracking().Where(item => tenants.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, token) : [];
        return new HelpRows(page.Select(item =>
        {
            var requester = people.GetValueOrDefault(item.RequesterId);
            return new HelpRow(item.Id, item.Subject, HelpNames.Of(item.Status), item.Excerpt, requester?.Name ?? HelpNames.Unknown, requester?.Picture, requester?.Unit,
                names.GetValueOrDefault(item.TenantId), item.TenantId, item.ToOperation, item.OpenedAt, item.LastMessageAt, item.WaitingSince, item.LastAnswerId > item.RequesterReadId);
        }).ToArray(), found.Count > HelpRules.PageSize);
    }

    /// <summary>Only the ones about a subject, and where someone's name or anything said has these words.</summary>
    public IQueryable<HelpRequestEntity> Matching(IQueryable<HelpRequestEntity> requests, string? subject, string? search)
    {
        if (!string.IsNullOrWhiteSpace(subject)) requests = requests.Where(item => item.Subject == subject);
        if (string.IsNullOrWhiteSpace(search)) return requests;
        var pattern = $"%{search.Trim().Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal)}%";
        return requests.Where(item => db.Users.Any(user => user.Id == item.RequesterId && EF.Functions.ILike(user.DisplayName, pattern, "\\")) ||
            db.HelpMessages.Any(message => message.RequestId == item.Id && EF.Functions.ILike(message.Body, pattern, "\\")));
    }

    /// <summary>Who waits comes first by who waits the longest; what does not wait, by what moved last.</summary>
    public static IQueryable<HelpRequestEntity> Ordered(IQueryable<HelpRequestEntity> requests, HelpStatus? status) => status == HelpStatus.Waiting
        ? requests.OrderBy(item => item.WaitingSince).ThenBy(item => item.Id)
        : requests.OrderByDescending(item => item.LastMessageAt).ThenByDescending(item => item.Id);

    public static HelpStatus? StatusOf(string? view) => view switch
    {
        "waiting" => HelpStatus.Waiting,
        "answered" => HelpStatus.Answered,
        "closed" => HelpStatus.Closed,
        _ => null
    };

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
