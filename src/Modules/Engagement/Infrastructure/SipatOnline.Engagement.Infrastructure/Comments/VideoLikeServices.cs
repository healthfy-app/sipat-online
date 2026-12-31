using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Engagement.Application.Comments.Likes;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The likes of the videos, and their report.</summary>
internal static class VideoLikeServices
{
    public static IServiceCollection AddVideoLikes(this IServiceCollection services)
    {
        services.AddScoped<IVideoLikeStore, EfVideoLikeStore>();
        services.AddScoped<IVideoLikeQueries, EfVideoLikeQueries>();
        services.AddScoped<VideoLikePlace>();
        services.AddScoped<IVideoLikeFigures, EfVideoLikeFigures>();
        services.AddSingleton<IVideoLikeMemory, VideoLikeMemory>();
        return services.AddScoped<VideoLikeReporting>();
    }
}
