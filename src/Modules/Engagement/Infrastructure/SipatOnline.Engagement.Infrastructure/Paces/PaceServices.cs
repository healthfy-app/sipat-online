using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Engagement.Application.Paces;

namespace SipatOnline.Engagement.Infrastructure.Paces;

/// <summary>How fast people write, and how often a visit is written down: the same for the chat, the comments and the help.</summary>
internal static class PaceServices
{
    public static IServiceCollection AddPaces(this IServiceCollection services)
    {
        services.AddSingleton<IWritingPace, SharedWritingPace>();
        return services.AddSingleton<IVisits, MemoryVisits>();
    }
}
