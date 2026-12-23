using Amazon.Runtime;
using Amazon.S3;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SipatOnline.Learning.Application.Certificates.Archive;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Infrastructure.Certificates.Archive;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>Where the videos, their originals and the certificates are kept: a bucket in R2, or a folder of the machine.</summary>
internal static class VideoStorageServices
{
    public static IServiceCollection AddVideoStorage(this IServiceCollection services, IConfiguration configuration)
    {
        var place = VideoStorageOptions.From(configuration);
        services.AddSingleton(place);
        services.AddFolder();
        return place.InBucket ? services.KeepInBucket(R2StorageOptions.From(configuration)) : services.KeepInFolder();
    }

    /// <summary>The folder, wherever the videos are kept: with them in the bucket, <see cref="CatalogVideoCopier"/> takes from it the ones that are still there.</summary>
    private static void AddFolder(this IServiceCollection services)
    {
        services.AddOptions<VideoFolderOptions>().BindConfiguration(VideoFolderOptions.SectionName);
        services.AddSingleton(provider => new FilePlatformCourseVideoStorage(
            provider.GetRequiredService<IOptions<VideoFolderOptions>>().Value.StoragePath,
            provider.GetRequiredService<IHostEnvironment>().IsDevelopment()));
    }

    private static IServiceCollection KeepInBucket(this IServiceCollection services, R2StorageOptions options)
    {
        SignedVideoUrl.Validate(options.PublicBaseUrl, options.UrlSigningKey);
        services.AddSingleton(options);
        services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(
            new BasicAWSCredentials(options.AccessKeyId, options.SecretAccessKey),
            new AmazonS3Config
            {
                ServiceURL = options.ServiceUrl,
                ForcePathStyle = true,
                AuthenticationRegion = "auto",
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
            }));
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IPlatformCourseVideoStorage, R2PlatformCourseVideoStorage>();
        services.AddSingleton<IVideoSourceStore, R2VideoSourceStore>();
        services.AddSingleton<ICertificateArchive, R2CertificateArchive>();
        services.AddScoped<CatalogVideoCopier>();
        return options.DirectUpload ? services.AddDirectUpload<R2DirectVideoUploadStore>() : services.AddDirectUpload<NoDirectVideoUploadStore>();
    }

    private static IServiceCollection KeepInFolder(this IServiceCollection services)
    {
        services.AddSingleton<IPlatformCourseVideoStorage>(provider => provider.GetRequiredService<FilePlatformCourseVideoStorage>());
        services.AddSingleton<IVideoSourceStore, FileVideoSourceStore>();
        // the certificates beside the videos, in the same folder
        services.AddSingleton<ICertificateArchive>(provider =>
            new FileCertificateArchive(provider.GetRequiredService<FilePlatformCourseVideoStorage>().StoragePath));
        return services.AddDirectUpload<NoDirectVideoUploadStore>();
    }

    /// <summary>One adapter for the uploads in one go and in parts: they are two ways to the same object.</summary>
    private static IServiceCollection AddDirectUpload<TStore>(this IServiceCollection services)
        where TStore : class, IDirectVideoUploadStore, IChunkedVideoUploadStore
    {
        services.AddSingleton<TStore>();
        services.AddSingleton<IDirectVideoUploadStore>(provider => provider.GetRequiredService<TStore>());
        services.AddSingleton<IChunkedVideoUploadStore>(provider => provider.GetRequiredService<TStore>());
        return services;
    }
}
