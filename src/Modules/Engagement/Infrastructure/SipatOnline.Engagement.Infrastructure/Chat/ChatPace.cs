using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Engagement.Infrastructure.Chat;

public sealed class ChatPace(ChatPulse pulse, IMemoryCache cache, ChatOptions options) : IChatPace
{
    public bool MayWrite(Guid user) => pulse.MayWrite(user);

    public void Wrote(Guid tenant, ChatPlace place, long id) => pulse.Wrote(tenant, place.Key, id);

    public bool FirstVisit(ChatViewer viewer, ChatPlace place)
    {
        var key = $"chat-visit:{viewer.User:N}:{viewer.Tenant:N}:{place.Unit:N}";
        if (cache.Get(key) is not null) return false;
        cache.Set(key, true, options.VisitKept);
        return true;
    }
}
