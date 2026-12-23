using Amazon.Runtime;
using Amazon.S3;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates.Archive;
using SipatOnline.Learning.Application.Conversion;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Learning.Infrastructure.Certificates.Archive;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>Where the videos, their originals and the certificates are kept: a bucket in R2, or a folder of the machine.</summary>
internal static class VideoStorageServices
{
    private const string ProviderSetting = "SipatOnline:VideoStorage:Provider";

    /// <summary>The folder of the videos when they are kept on the machine (the volume of the videos in Docker).</summary>
    private const string FolderSetting = "SipatOnline:PlatformCatalog:StoragePath";

    public static IServiceCollection AddVideoStorage(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration[ProviderSetting];
        if (string.Equals(provider, "R2", StringComparison.OrdinalIgnoreCase)) return services.AddBucket(R2StorageOptions.From(configuration));
        if (string.IsNullOrEmpty(provider) || string.Equals(provider, "File", StringComparison.OrdinalIgnoreCase))
            return services.AddFolder(configuration[FolderSetting]);

        throw new InvalidOperationException($"Configure {ProviderSetting} como File ou R2.");
    }

    private static IServiceCollection AddBucket(this IServiceCollection services, R2StorageOptions options)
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
        return options.DirectUpload ? services.AddDirectUpload<R2DirectVideoUploadStore>() : services.AddDirectUpload<NoDirectVideoUploadStore>();
    }

    private static IServiceCollection AddFolder(this IServiceCollection services, string? path)
    {
        services.AddSingleton<IPlatformCourseVideoStorage>(provider => new FilePlatformCourseVideoStorage(path, IsDevelopment(provider)));
        services.AddSingleton<IVideoSourceStore, FileVideoSourceStore>();
        // the certificates beside the videos, in the same folder
        services.AddSingleton<ICertificateArchive>(provider =>
            new FileCertificateArchive(FilePlatformCourseVideoStorage.FolderOf(path, IsDevelopment(provider))));
        return services.AddDirectUpload<NoDirectVideoUploadStore>();
    }

    private static bool IsDevelopment(IServiceProvider provider) => provider.GetRequiredService<IHostEnvironment>().IsDevelopment();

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
