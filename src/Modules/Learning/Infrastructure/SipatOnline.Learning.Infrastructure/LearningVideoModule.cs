using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SipatOnline.Learning.Infrastructure;

/// <summary>The videos of the Learning module: where they are kept (R2 or a folder), their conversion, subtitles and dubs.</summary>
public static class LearningVideoModule
{
    public static IServiceCollection AddLearningVideos(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddVideoStorage(configuration);
        services.AddVideoConversion(configuration);
        services.AddVideoCaptions(configuration);
        services.AddVideoDubs();
        return services;
    }
}
