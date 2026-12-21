using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Text;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>The groups and the messages as the people read them. Of the company of the address only (the global filter).</summary>
public sealed class ChatPageReading(PlatformDbContext db, ChatModeration moderation, ChatOptions options, TimeProvider clock)
{
    /// <summary>
    /// The groups the viewer is in, with their newest message and how many the viewer did not read yet, all in one reading:
    /// the state is asked every minute by every page open. A participant is in their own unit's group; a coordinator also in
    /// the ones they coordinate; who administers, in all of them.
    /// </summary>
    public async Task<IReadOnlyList<ChatGroup>> GroupsAsync(ChatViewer viewer, CancellationToken cancellationToken)
    {
        var me = viewer.User;
        var own = viewer.UnitId;
        var every = viewer.Reach.WholeCompany;
        var reached = viewer.Reach.Units?.ToArray() ?? [];
        var messages = db.ChatMessages.AsNoTracking();
        var shown = messages.Where(item => item.RemovedAt == null && item.HiddenAt == null && item.AuthorId != me);
        var reads = db.ChatReads.AsNoTracking().Where(item => item.UserId == me);
        var found = await db.Tenants.AsNoTracking().Where(company => company.Id == viewer.Tenant).Select(company => new
        {
            Last = messages.Where(item => item.UnitId == null).Max(item => (long?)item.Id) ?? 0,
            Unread = shown.Count(item => item.UnitId == null &&
                item.Id > (reads.Where(read => read.GroupId == Guid.Empty).Select(read => (long?)read.LastReadId).FirstOrDefault() ?? 0)),
            Units = db.CompanyUnits.AsNoTracking()
                .Where(unit => unit.IsActive && !unit.ChatDisabled && (every || unit.Id == own || reached.Contains(unit.Id)))
                .OrderBy(unit => unit.Name).Select(unit => new
                {
                    unit.Id,
                    unit.Name,
                    Last = messages.Where(item => item.UnitId == unit.Id).Max(item => (long?)item.Id) ?? 0,
                    Unread = shown.Count(item => item.UnitId == unit.Id &&
                        item.Id > (reads.Where(read => read.GroupId == unit.Id).Select(read => (long?)read.LastReadId).FirstOrDefault() ?? 0))
                }).ToList()
        }).SingleOrDefaultAsync(cancellationToken);
        if (found is null) return [new ChatGroup(ChatGroups.Key(null), ChatGroups.GeneralName, 0, 0)];
        return [new ChatGroup(ChatGroups.Key(null), ChatGroups.GeneralName, found.Unread, found.Last),
            .. found.Units.Select(unit => new ChatGroup(ChatGroups.Key(unit.Id), unit.Name, unit.Unread, unit.Last))];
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

        var authors = rows.Where(item => !item.FromOperation).Select(item => item.AuthorId).Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(user => authors.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.DisplayName, cancellationToken);
        var pictures = await db.UserPictures.AsNoTracking().Where(picture => authors.Contains(picture.UserId))
            .ToDictionaryAsync(picture => picture.UserId, picture => picture.Version, cancellationToken);
        var removedSince = clock.GetUtcNow() - options.RemovedShownFor;
        var removed = after is null ? []
            : await all.Where(item => item.RemovedAt > removedSince || item.HiddenAt > removedSince).Select(item => item.Id).ToListAsync(cancellationToken);

        // what was removed is read only by who moderates it
        var rowIds = rows.Select(item => item.Id).ToArray();
        var moderated = !viewer.Moderates || rowIds.Length == 0 ? []
            : (await moderation.Of(viewer, db.ChatMessages.AsNoTracking()).Where(item => rowIds.Contains(item.Id)).Select(item => item.Id).ToListAsync(cancellationToken)).ToHashSet();
        var muteable = await CompanyLevels.ModeratedAsync(db, viewer.Tenant, viewer.Reach, viewer.Moderates ? authors : [], cancellationToken);
        var messages = rows.Select(item => new ChatMessage(item.Id, item.AuthorId,
            item.FromOperation ? SpeakerNames.Operation : names.GetValueOrDefault(item.AuthorId, SpeakerNames.Unknown),
            item.FromOperation || !pictures.TryGetValue(item.AuthorId, out var version) ? null : UserPictureEntity.Link(item.AuthorId, version),
            item.AuthorId == viewer.User, item.FromOperation,
            (item.RemovedAt is null && item.HiddenAt is null) || moderated.Contains(item.Id) ? item.Body : null, item.SentAt, item.RemovedAt is not null || item.HiddenAt is not null,
            moderated.Contains(item.Id), item.AuthorId != viewer.User && !item.FromOperation && muteable.Contains(item.AuthorId))).ToArray();
        return new ChatPage(messages, removed, more);
    }
}
