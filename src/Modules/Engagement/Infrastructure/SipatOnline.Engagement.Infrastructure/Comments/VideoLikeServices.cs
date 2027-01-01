using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Engagement.Application.Comments.Likes;
using SipatOnline.Engagement.Application.Comments.Likes.Lists;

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
        services.AddScoped<LikePeriods>();
        services.AddScoped<VideoLikeReporting>();
        // who is behind each number of the report
        services.AddScoped<LikeReach>();
        services.AddScoped<LikedVideoTitles>();
        return services.AddScoped<IVideoLikeLists, EfVideoLikeLists>();
    }
}
