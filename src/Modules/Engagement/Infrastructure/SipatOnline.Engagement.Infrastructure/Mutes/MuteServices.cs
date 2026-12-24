using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Engagement.Application.Mutes;

namespace SipatOnline.Engagement.Infrastructure.Mutes;

/// <summary>Who is silenced, in the chat and in the comments at once.</summary>
internal static class MuteServices
{
    public static IServiceCollection AddMutes(this IServiceCollection services)
    {
        services.AddScoped<IMuteList, EfMuteList>();
        return services.AddScoped<SetMute>();
    }
}
