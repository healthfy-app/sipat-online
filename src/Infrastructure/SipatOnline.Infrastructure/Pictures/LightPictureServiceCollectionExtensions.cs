using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application.Pictures;

namespace SipatOnline.Infrastructure.Pictures;

/// <summary>The light pictures: their options, checked when the API starts, and the one converter every request shares.</summary>
public static class LightPictureServiceCollectionExtensions
{
    // the image has one ffmpeg: whoever sets another for the videos sets it for the pictures too
    private const string VideoFfmpegPath = "SipatOnline:VideoConversion:FfmpegPath";

    public static IServiceCollection AddLightPictures(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<LightPictureOptions>()
            .Configure(options =>
            {
                // left blank it is not said: the pictures go on with the one of the image
                if (configuration[VideoFfmpegPath] is { } path && !string.IsNullOrWhiteSpace(path)) options.FfmpegPath = path;
            })
            .Bind(configuration.GetSection(LightPictureOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.FfmpegPath) && options is { SmallEnoughBytes: >= 0, KeptBytes: > 0, AtOnce: > 0 } &&
                    options.Patience > TimeSpan.Zero && options.ConversionTimeout > TimeSpan.Zero && options.RetryAfter > TimeSpan.Zero,
                "The light pictures need the path of ffmpeg, and sizes and waits above zero.")
            .ValidateOnStart();
        services.AddSingleton<FfmpegWebp>();
        services.AddSingleton<ILightPictures, LightPictureConverter>();
        return services;
    }
}
