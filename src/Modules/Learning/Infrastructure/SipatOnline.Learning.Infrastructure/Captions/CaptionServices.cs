using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Learning.Application.Captions.Translations;
using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>The subtitles from the speech and their translations. The worker, which makes the dubs too, runs only once the account and the token are set.</summary>
internal static class CaptionServices
{
    public static IServiceCollection AddVideoCaptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<VideoCaptionOptions>().BindConfiguration(VideoCaptionOptions.SectionName)
            .Validate(options => options.IsValid, $"{VideoCaptionOptions.SectionName}: the times must be positive, with at least one attempt.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<VideoCaptionOptions>>().Value);
        services.AddSingleton(provider => provider.GetRequiredService<VideoCaptionOptions>().Queue);
        services.AddSingleton(provider => provider.GetRequiredService<VideoCaptionOptions>().Pace);

        services.AddEngines();

        services.AddSingleton<VideoCaptionActivity>();
        services.AddSingleton<ICaptionLog, CaptionLog>();

        services.AddScoped<ICaptionJobs, EfCaptionJobs>();
        services.AddScoped<ICaptionQueueStore, EfCaptionQueueStore>();
        services.AddScoped<IVideoCaptionRows, EfVideoCaptionRows>();

        services.AddScoped<CaptionQueue>();
        services.AddScoped<MissingTranslations>();
        services.AddScoped<CaptionResults>();
        services.AddScoped<CaptionStates>();
        services.AddScoped<CaptionChanges>();
        services.AddScoped<LibraryCaptionProgress>();
        services.AddScoped<SignLanguageCatchUp>();


        services.AddScoped<QueueTry>();
        services.AddScoped<QueueHead>();
        services.AddScoped<QueueHolding>();
        services.AddScoped<CaptionMaking>();

        services.AddScoped<CaptionTurn>();
        if (configuration.GetSection(VideoCaptionOptions.SectionName).Get<VideoCaptionOptions>() is { Enabled: true })
            services.AddHostedService<VideoCaptionWorker>();
        return services;
    }

    /// <summary>Who hears and who translates: models on the Workers AI account, and the government's translator for Libras.</summary>
    private static void AddEngines(this IServiceCollection services)
    {
        services.AddHttpClient<WorkersAiSpeechClient>((provider, client) => client.Timeout = Options(provider).SpeechTimeout);
        services.AddHttpClient<ITextTranslator, WorkersAiTextTranslator>((provider, client) => client.Timeout = Options(provider).TranslationTimeout);

        services.AddHttpClient<VLibrasGlossTranslator>((provider, client) =>
        {
            client.Timeout = Options(provider).LibrasTimeout;
            client.DefaultRequestHeaders.UserAgent.ParseAdd(Options(provider).LibrasUserAgent);
        });
        services.AddScoped<VideoSound>();
        services.AddScoped<ICaptionTranslators, CaptionTranslators>();
        services.AddScoped<IVideoSpeech, SpeechTranscription>();

    }

    private static VideoCaptionOptions Options(IServiceProvider provider) => provider.GetRequiredService<VideoCaptionOptions>();
}
