using Amazon.Runtime;
using Amazon.S3;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Infrastructure.Certificates.Archive;

namespace SipatOnline.Learning.Infrastructure;

/// <summary>The videos of the Learning module: where they are kept (R2 or a folder), their conversion, subtitles and dubs.</summary>
public static class LearningVideoModule
{
    public static IServiceCollection AddLearningVideos(this IServiceCollection services, IConfiguration configuration)
    {
        AddPlatformCourseVideoStorage(services, configuration);
        AddVideoConversion(services, configuration);
        AddVideoCaptions(services, configuration);
        return services;
    }

    private static void AddPlatformCourseVideoStorage(IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["SipatOnline:VideoStorage:Provider"];
        var isR2 = string.Equals(provider, "R2", StringComparison.OrdinalIgnoreCase);
        if (!isR2 && !string.IsNullOrEmpty(provider) &&
            !string.Equals(provider, "File", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Configure SipatOnline:VideoStorage:Provider como File ou R2.");
        }

        if (isR2)
        {
            var options = new R2StorageOptions
            {
                ServiceUrl = RequireR2Setting(configuration, nameof(R2StorageOptions.ServiceUrl)),
                AccessKeyId = RequireR2Setting(configuration, nameof(R2StorageOptions.AccessKeyId)),
                SecretAccessKey = RequireR2Setting(configuration, nameof(R2StorageOptions.SecretAccessKey)),
                Bucket = RequireR2Setting(configuration, nameof(R2StorageOptions.Bucket)),
                DirectUpload = configuration.GetValue<bool>(
                    $"{R2StorageOptions.SectionName}:{nameof(R2StorageOptions.DirectUpload)}"),
                PublicBaseUrl = configuration[$"{R2StorageOptions.SectionName}:{nameof(R2StorageOptions.PublicBaseUrl)}"]
                    ?.Trim().TrimEnd('/') ?? string.Empty,
                UrlSigningKey = configuration[$"{R2StorageOptions.SectionName}:{nameof(R2StorageOptions.UrlSigningKey)}"]
                    ?? string.Empty,
                LocalCopyPath = configuration[$"{R2StorageOptions.SectionName}:{nameof(R2StorageOptions.LocalCopyPath)}"]
                    ?.Trim() ?? string.Empty,
                KeepLocalCopy = configuration.GetValue<bool>(
                    $"{R2StorageOptions.SectionName}:{nameof(R2StorageOptions.KeepLocalCopy)}")
            };
            if (configuration.GetValue<int?>($"{R2StorageOptions.SectionName}:LocalCopyMinFreeGb") is { } minFreeGb and >= 0)
            {
                options.LocalCopyMinFreeBytes = minFreeGb * 1024L * 1024 * 1024;
            }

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
            services.AddSingleton<ICertificateArchive, R2CertificateArchive>();
            if (options.DirectUpload)
            {
                AddDirectUpload<R2DirectVideoUploadStore>(services);
            }
            else
            {
                AddDirectUpload<NoDirectVideoUploadStore>(services);
            }

            return;
        }

        AddDirectUpload<NoDirectVideoUploadStore>(services);
        services.AddSingleton<IPlatformCourseVideoStorage>(serviceProvider =>
            new FilePlatformCourseVideoStorage(
                configuration["SipatOnline:PlatformCatalog:StoragePath"],
                serviceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment()));
        // the certificates beside the videos, in the same folder (the volume of the videos in Docker)
        services.AddSingleton<ICertificateArchive>(serviceProvider =>
        {
            var configured = configuration["SipatOnline:PlatformCatalog:StoragePath"];
            return new FileCertificateArchive(!string.IsNullOrWhiteSpace(configured) ? configured
                : serviceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment()
                    ? Path.Combine(AppContext.BaseDirectory, "platform-course-videos")
                    : null);
        });
    }

    /// <summary>One adapter for the uploads in one go and in parts: they are two ways to the same object.</summary>
    private static void AddDirectUpload<TStore>(IServiceCollection services)
        where TStore : class, IDirectVideoUploadStore, IChunkedVideoUploadStore
    {
        services.AddSingleton<TStore>();
        services.AddSingleton<IDirectVideoUploadStore>(provider => provider.GetRequiredService<TStore>());
        services.AddSingleton<IChunkedVideoUploadStore>(provider => provider.GetRequiredService<TStore>());
    }

    /// <summary>Subtitles from the speech (Whisper on Workers AI): the worker runs only once the account and the token are set.</summary>
    private static void AddVideoCaptions(IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(VideoCaptionOptions.SectionName).Get<VideoCaptionOptions>() ?? new VideoCaptionOptions();
        services.AddSingleton(options);
        services.AddHttpClient<WorkersAiSpeechClient>(client => client.Timeout = TimeSpan.FromMinutes(5));
        // the translation of the subtitles: an open model on the same Workers AI account
        services.AddHttpClient<ITextTranslator, WorkersAiTextTranslator>(client => client.Timeout = TimeSpan.FromMinutes(3));
        // Libras: the government's translator gives the signs of each sentence, once per video. It answers 403 to a
        // request with no User-Agent, which is how HttpClient asks by default: every video fell back to word by word
        services.AddHttpClient<VLibrasGlossTranslator>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SipatOnline/1.0 (+https://sipatonline.com)");
        });
        // the dub: a voice on the same Workers AI account, one sentence per request
        services.AddHttpClient<ISpeechSynthesizer, WorkersAiSpeechSynthesizer>(client => client.Timeout = TimeSpan.FromMinutes(2));
        services.AddScoped<IDubJobs, EfDubJobs>();
        services.AddScoped<IDubQueueStore, EfDubQueueStore>();
        services.AddScoped<DubQueue>();
        services.AddScoped<DubDelivery>();
        services.AddScoped<DubResults>();
        services.AddScoped<DubSoundtrack>();
        services.AddScoped<VideoDubPipeline>();
        services.AddSingleton<VideoCaptionActivity>();
        services.AddSingleton(new CaptionQueueSettings(options.RetryAfter, options.MaximumAttempts, options.AutoCaption, options.Languages));
        services.AddScoped<ICaptionJobs, EfCaptionJobs>();
        services.AddScoped<ICaptionQueueStore, EfCaptionQueueStore>();
        services.AddSingleton<ICaptionFileFormat, VttCaptionFormat>();
        services.AddScoped<CaptionQueue>();
        services.AddScoped<MissingTranslations>();
        services.AddScoped<CaptionResults>();
        services.AddScoped<IVideoCaptionReads, EfVideoCaptionReads>();
        services.AddScoped<SpeechTranscription>();
        services.AddScoped<CaptionTranslators>();
        services.AddScoped<VideoCaptionPipeline>();
        services.AddScoped<SignLanguageCatchUp>();
        if (options.Enabled)
        {
            services.AddHostedService<VideoCaptionWorker>();
        }
    }

    private static void AddVideoConversion(IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(VideoConversionOptions.SectionName).Get<VideoConversionOptions>()
            ?? new VideoConversionOptions();
        if (options.Enabled && string.IsNullOrWhiteSpace(options.WorkPath))
        {
            throw new InvalidOperationException($"Configure {VideoConversionOptions.SectionName}:WorkPath.");
        }

        if (options.LeaseRenewInterval <= TimeSpan.Zero || options.LeaseRenewInterval >= options.LeaseDuration)
        {
            throw new InvalidOperationException(
                $"{VideoConversionOptions.SectionName}:LeaseRenewInterval must be positive and shorter than LeaseDuration.");
        }

        services.AddSingleton(options);
        services.AddSingleton<VideoConversionSignal>();
        services.AddSingleton<VideoConversionInstance>();
        services.AddSingleton<VideoConversionActivity>();
        services.AddSingleton<FfmpegVideoTranscoder>();
        if (string.Equals(configuration["SipatOnline:VideoStorage:Provider"], "R2", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IVideoSourceStore, R2VideoSourceStore>();
        }
        else
        {
            services.AddSingleton<IVideoSourceStore, FileVideoSourceStore>();
        }

        services.AddScoped<IVideoConversionQueue, EfVideoConversionQueue>();
        services.AddSingleton<IConversionLog, ConversionLog>();
        services.AddSingleton<ConversionLeases>();
        services.AddScoped<IConversionJobs, EfConversionJobs>();
        services.AddScoped<IConvertedVideos, EfConvertedVideos>();
        services.AddScoped<ConversionSources>();
        services.AddScoped<ConversionFailure>();
        services.AddScoped<ConversionResults>();
        services.AddScoped<ConversionQueue>();
        services.AddScoped<VideoConversionRun>();
        services.AddScoped<VideoConversionProcessor>();
        if (options.Enabled && options.RunInBackground)
        {
            // One worker per instance, one conversion at a time; instances share the queue through leases.
            services.AddHostedService<VideoConversionWorker>();
        }
    }

    private static string RequireR2Setting(IConfiguration configuration, string field) =>
        configuration[$"{R2StorageOptions.SectionName}:{field}"] is { Length: > 0 } value && !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidOperationException($"Configure {R2StorageOptions.SectionName}:{field}.");
}
