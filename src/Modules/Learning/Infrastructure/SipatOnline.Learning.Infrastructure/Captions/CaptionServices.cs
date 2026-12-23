using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>The subtitles from the speech, their translations and the dubs. The worker runs only once the account and the token are set.</summary>
internal static class CaptionServices
{
    public static IServiceCollection AddVideoCaptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<VideoCaptionOptions>().BindConfiguration(VideoCaptionOptions.SectionName)
            .Validate(options => options.IsValid, $"{VideoCaptionOptions.SectionName}: the times must be positive, with at least one attempt, and the dub no slower than the original.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<VideoCaptionOptions>>().Value);
        services.AddSingleton(provider => provider.GetRequiredService<VideoCaptionOptions>().Queue);
        services.AddSingleton(provider => provider.GetRequiredService<VideoCaptionOptions>().Pace);
        services.AddSingleton(provider => new DubSettings(provider.GetRequiredService<VideoCaptionOptions>().DubMaximumSpeed));
        services.AddEngines();

        services.AddSingleton<VideoCaptionActivity>();
        services.AddSingleton<ICaptionLog, CaptionLog>();
        services.AddSingleton<IDubLog, DubLog>();
        services.AddScoped<ICaptionJobs, EfCaptionJobs>();
        services.AddScoped<ICaptionQueueStore, EfCaptionQueueStore>();
        services.AddScoped<IVideoCaptionRows, EfVideoCaptionRows>();
        services.AddScoped<IDubJobs, EfDubJobs>();
        services.AddScoped<IDubQueueStore, EfDubQueueStore>();
        services.AddScoped<CaptionQueue>();
        services.AddScoped<MissingTranslations>();
        services.AddScoped<CaptionResults>();
        services.AddScoped<CaptionStates>();
        services.AddScoped<LibraryCaptionProgress>();
        services.AddScoped<SignLanguageCatchUp>();
        services.AddScoped<DubQueue>();
        services.AddScoped<DubDelivery>();
        services.AddScoped<DubResults>();

        services.AddScoped<QueueTry>();
        services.AddScoped<QueueHead>();
        services.AddScoped<QueueHolding>();
        services.AddScoped<CaptionMaking>();
        services.AddScoped<DubMaking>();
        services.AddScoped<CaptionTurn>();
        if (configuration.GetSection(VideoCaptionOptions.SectionName).Get<VideoCaptionOptions>() is { Enabled: true })
            services.AddHostedService<VideoCaptionWorker>();
        return services;
    }

    /// <summary>Who hears, who translates and who speaks: models on the Workers AI account, and the government's translator for Libras.</summary>
    private static void AddEngines(this IServiceCollection services)
    {
        services.AddHttpClient<WorkersAiSpeechClient>((provider, client) => client.Timeout = Options(provider).SpeechTimeout);
        services.AddHttpClient<ITextTranslator, WorkersAiTextTranslator>((provider, client) => client.Timeout = Options(provider).TranslationTimeout);
        services.AddHttpClient<ISpeechSynthesizer, WorkersAiSpeechSynthesizer>((provider, client) => client.Timeout = Options(provider).VoiceTimeout);
        // It answers 403 to a request with no User-Agent, which is how HttpClient asks by default: every video fell back to
        // word by word
        services.AddHttpClient<VLibrasGlossTranslator>((provider, client) =>
        {
            client.Timeout = Options(provider).LibrasTimeout;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SipatOnline/1.0 (+https://sipatonline.com)");
        });
        services.AddScoped<VideoSound>();
        services.AddScoped<ICaptionTranslators, CaptionTranslators>();
        services.AddScoped<IVideoSpeech, SpeechTranscription>();
        services.AddScoped<IDubStudio, DubStudio>();
    }

    private static VideoCaptionOptions Options(IServiceProvider provider) => provider.GetRequiredService<VideoCaptionOptions>();
}
