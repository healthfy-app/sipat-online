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
public sealed class ChatPageReading(PlatformDbContext db, ChatModeration moderation, ChatPulse pulse, ChatOptions options, TimeProvider clock)
{
    public async Task<IReadOnlyList<ChatGroup>> GroupsAsync(ChatViewer viewer, IReadOnlyList<(Guid? Unit, string Name)> groups, CancellationToken cancellationToken)
    {
        var reads = await db.ChatReads.AsNoTracking().Where(item => item.UserId == viewer.User)
            .ToDictionaryAsync(item => item.GroupId, item => item.LastReadId, cancellationToken);
        var shown = new List<ChatGroup>();
        foreach (var (unit, name) in groups)
        {
            var last = await LastAsync(viewer.Tenant, unit, cancellationToken);
            var read = reads.GetValueOrDefault(unit ?? Guid.Empty);
            var unread = last <= read ? 0 : await db.ChatMessages.AsNoTracking().CountAsync(item =>
                item.UnitId == unit && item.Id > read && item.RemovedAt == null && item.HiddenAt == null && item.AuthorId != viewer.User, cancellationToken);
            shown.Add(new ChatGroup(ChatGroups.Key(unit), name, unread, last));
        }

        return shown;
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

    /// <summary>The newest message of a group, as the chat keeps it in memory.</summary>
    private async Task<long> LastAsync(Guid tenant, Guid? unit, CancellationToken cancellationToken)
    {
        var key = unit ?? Guid.Empty;
        if (pulse.Last(tenant, key) is { } kept) return kept;
        var last = await db.ChatMessages.AsNoTracking().Where(item => item.UnitId == unit).MaxAsync(item => (long?)item.Id, cancellationToken) ?? 0;
        pulse.Keep(tenant, key, last);
        return last;
    }
}
