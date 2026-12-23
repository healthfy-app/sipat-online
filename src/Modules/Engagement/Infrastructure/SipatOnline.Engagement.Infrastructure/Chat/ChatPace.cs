using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Infrastructure.Paces;

namespace SipatOnline.Engagement.Infrastructure.Chat;

public sealed class ChatPace(WritingPace pace, IMemoryCache cache, ChatOptions options) : IChatPace
{
    public bool MayWrite(Guid user) => pace.MayWrite(user);

    public bool FirstVisit(ChatViewer viewer, ChatPlace place)
    {
        var key = $"chat-visit:{viewer.User:N}:{viewer.Tenant:N}:{place.Unit:N}";
        if (cache.Get(key) is not null) return false;
        cache.Set(key, true, options.VisitKept);
        return true;
    }
}
