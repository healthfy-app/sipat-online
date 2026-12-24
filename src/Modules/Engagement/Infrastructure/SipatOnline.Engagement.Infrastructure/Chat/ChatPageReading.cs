using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>The groups and the messages as the people read them. Of the company of the address only (the global filter).</summary>
public sealed class ChatPageReading(PlatformDbContext db, ChatModeration moderation, ChatOptions options, TimeProvider clock)
{
    /// <summary>
    /// The groups the viewer is in, with their newest message and how many the viewer did not read yet, all in one reading:
    /// the state is asked every minute by every page open. A participant is in their own unit's group; a coordinator also in
    /// the ones they coordinate; who administers, in all of them. What was not read is counted only as far as it is shown
    /// (<see cref="ChatLimits.UnreadCounted"/>): who never opened the chat would have every message of the company counted.
    /// </summary>
    public async Task<IReadOnlyList<ChatGroup>> GroupsAsync(ChatViewer viewer, CancellationToken cancellationToken)
    {
        var me = viewer.User;
        var units = UnitsOf(viewer);
        var messages = db.ChatMessages.AsNoTracking().OfCompany(viewer.Tenant);
        var shown = messages.Where(item => item.RemovedAt == null && item.HiddenAt == null && item.AuthorId != me);
        var reads = db.ChatReads.AsNoTracking().Where(item => item.UserId == me);
        var found = await db.Tenants.AsNoTracking().Where(company => company.Id == viewer.Tenant).Select(company => new
        {
            Last = messages.Where(item => item.UnitId == null).Max(item => (long?)item.Id) ?? 0,
            Unread = shown.Where(item => item.UnitId == null &&
                item.Id > (reads.Where(read => read.GroupId == Guid.Empty).Select(read => (long?)read.LastReadId).FirstOrDefault() ?? 0))
                .OrderBy(item => item.Id).Take(ChatLimits.UnreadCounted).Count(),
            Units = units.OrderBy(unit => unit.Name).Select(unit => new
            {
                unit.Id,
                unit.Name,
                Last = messages.Where(item => item.UnitId == unit.Id).Max(item => (long?)item.Id) ?? 0,
                Unread = shown.Where(item => item.UnitId == unit.Id &&
                    item.Id > (reads.Where(read => read.GroupId == unit.Id).Select(read => (long?)read.LastReadId).FirstOrDefault() ?? 0))
                    .OrderBy(item => item.Id).Take(ChatLimits.UnreadCounted).Count()
            }).ToList()
        }).SingleOrDefaultAsync(cancellationToken);
        if (found is null) return [new ChatGroup(ChatGroups.Key(null), ChatGroupNames.General, 0, 0)];
        return [new ChatGroup(ChatGroups.Key(null), ChatGroupNames.General, found.Unread, found.Last),
            .. found.Units.Select(unit => new ChatGroup(ChatGroups.Key(unit.Id), unit.Name, unit.Unread, unit.Last))];
    }

    /// <summary>The units whose groups the viewer is in, of the ones with the chat open.</summary>
    private IQueryable<CompanyUnitEntity> UnitsOf(ChatViewer viewer)
    {
        var own = viewer.UnitId;
        var every = viewer.Reach.WholeCompany;
        var reached = viewer.Reach.Units?.ToArray() ?? [];
        return db.CompanyUnits.AsNoTracking().Where(unit => unit.IsActive && !unit.ChatDisabled && (every || unit.Id == own || reached.Contains(unit.Id)));
    }

    public async Task<ChatPage> PageAsync(ChatViewer viewer, ChatPlace place, long? after, long? before, CancellationToken cancellationToken)
    {
        var unit = place.Unit;
        var all = db.ChatMessages.AsNoTracking().Where(item => item.UnitId == unit);
        List<ChatMessageEntity> rows;
        var more = false;
        if (after is { } since)
        {
            rows = await all.Where(item => item.Id > since).OrderBy(item => item.Id).Take(ChatLimits.PageSize * 2).ToListAsync(cancellationToken);
        }
        else
        {
            rows = await all.Where(item => before == null || item.Id < before).OrderByDescending(item => item.Id).Take(ChatLimits.PageSize + 1).ToListAsync(cancellationToken);
            more = rows.Count > ChatLimits.PageSize;
            rows = rows.Take(ChatLimits.PageSize).Reverse().ToList();
        }

        // the names and pictures in one reading, and none at all when nothing came (what an open chat asks every few seconds)
        var authors = rows.Where(item => !item.FromOperation).Select(item => item.AuthorId).Distinct().ToArray();
        var people = authors.Length == 0 ? []
            : await db.Users.AsNoTracking().Where(user => authors.Contains(user.Id))
                .Select(user => new { user.Id, user.DisplayName, Picture = db.UserPictures.Where(picture => picture.UserId == user.Id).Select(picture => picture.Version).FirstOrDefault() })
                .ToListAsync(cancellationToken);
        var names = people.ToDictionary(user => user.Id, user => user.DisplayName);
        var pictures = people.Where(user => user.Picture is not null).ToDictionary(user => user.Id, user => user.Picture!);
        // only the messages removed lately are read, by the partial index of the removed ones (IX_Messages_Removed)
        var removedSince = clock.GetUtcNow() - options.RemovedShownFor;
        var removed = after is null ? []
            : await all.Where(item => item.RemovedAt > removedSince || item.HiddenAt > removedSince).Select(item => item.Id).ToListAsync(cancellationToken);

        // what was removed is read only by who moderates it
        var rowIds = rows.Select(item => item.Id).ToArray();
        var moderated = !viewer.Moderates || rowIds.Length == 0 ? []
            : (await moderation.Of(viewer, db.ChatMessages.AsNoTracking()).Where(item => rowIds.Contains(item.Id)).Select(item => item.Id).ToListAsync(cancellationToken)).ToHashSet();
        var muteable = !viewer.Moderates || authors.Length == 0 ? new HashSet<Guid>()
            : await CompanyLevels.ModeratedAsync(db, viewer.Tenant, viewer.Reach, authors, cancellationToken);
        var messages = rows.Select(item => ChatMessageView.Of(viewer,
            new ChatLine(item.Id, item.AuthorId, item.FromOperation, item.Body, item.SentAt, item.RemovedAt is not null || item.HiddenAt is not null),
            names.GetValueOrDefault(item.AuthorId),
            pictures.TryGetValue(item.AuthorId, out var version) ? UserPictureEntity.Link(item.AuthorId, version) : null,
            moderated.Contains(item.Id), muteable.Contains(item.AuthorId))).ToArray();
        return new ChatPage(messages, removed, more);
    }
}
