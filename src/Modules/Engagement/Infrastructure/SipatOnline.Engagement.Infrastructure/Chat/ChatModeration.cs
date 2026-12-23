using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>
/// The messages that are theirs to moderate: all of them for the administration; for a coordinator, what is in the groups
/// of their units and, in the general one, what the people of their units wrote. The company is the one of the address:
/// the global filter keeps the others' messages out; the people are not under it, so they are looked up in the company.
/// </summary>
public sealed class ChatModeration(PlatformDbContext db)
{
    public IQueryable<ChatMessageEntity> Of(ChatViewer viewer, IQueryable<ChatMessageEntity> messages)
    {
        if (viewer.Reach.Units is not { } reached) return messages;
        var units = reached.ToArray();
        var people = db.Users.OfCompany(viewer.Tenant).Where(user => user.UnitId != null && units.Contains(user.UnitId.Value));
        return messages.Where(item => item.UnitId != null
            ? units.Contains(item.UnitId.Value)
            : !item.FromOperation && people.Any(user => user.Id == item.AuthorId));
    }
}
