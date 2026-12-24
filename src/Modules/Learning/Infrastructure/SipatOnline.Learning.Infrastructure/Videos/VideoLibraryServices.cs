using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Application.CompanyVideos.Uploads;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Pictures;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Contracts;
using SipatOnline.Learning.Infrastructure.CompanyVideos;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>The library of videos: the operation's, and what each company sends itself.</summary>
internal static class VideoLibraryServices
{
    public static IServiceCollection AddVideoLibrary(this IServiceCollection services)
    {
        services.AddOptions<VideoLinkOptions>().BindConfiguration(VideoLinkOptions.SectionName)
            .Validate(options => options.IsValid, $"{VideoLinkOptions.SectionName}: every time must be positive, and no link may last more than 7 days.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<VideoLinkOptions>>().Value);

        services.AddScoped<IVideoLibraryReads, EfVideoLibraryReads>();
        services.AddScoped<IVideoLibraryStore, EfVideoLibraryStore>();
        services.AddScoped<IVideoPictureStore, EfVideoPictureStore>();
        services.AddScoped<VideoHandover>();
        // how the videos look, and where they come from, told to the other modules
        services.AddScoped<IVideoCards, VideoCards>();
        services.AddScoped<IVideoFileHost, VideoFileHost>();
        services.AddScoped<VideoAcceptance>();
        services.AddScoped<NewVideos>();
        services.AddScoped<ChunkedUploads>();
        services.AddScoped<ChangeableVideos>();

        services.AddScoped<IVideoCompanyStore, EfVideoCompanyStore>();
        services.AddScoped<IPrivateVideos, EfPrivateVideos>();
        services.AddScoped<ICompanyVideoReads, EfCompanyVideoReads>();
        services.AddScoped<ICompanyVideoAccounts, EfCompanyVideoAccounts>();
        services.AddScoped<ICompanyVideoUploadStore, EfCompanyVideoUploadStore>();
        services.AddScoped<CompanyVideoUploads>();
        services.AddScoped<CompanyVideoSending>();
        return services;
    }
}
