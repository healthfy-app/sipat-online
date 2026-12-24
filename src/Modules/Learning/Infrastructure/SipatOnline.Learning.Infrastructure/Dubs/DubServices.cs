using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>The dubs: who speaks, how it is mixed and where it is kept. The queue and its worker are the subtitles' (<see cref="CaptionServices"/>).</summary>
internal static class DubServices
{
    public static IServiceCollection AddVideoDubs(this IServiceCollection services)
    {
        services.AddOptions<VideoDubOptions>().BindConfiguration(VideoDubOptions.SectionName)
            .Validate(options => options.IsValid, $"{VideoDubOptions.SectionName}: the dub must be no slower than the original, with a voice of each kind, and the times positive.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<VideoDubOptions>>().Value);
        services.AddSingleton(provider => provider.GetRequiredService<VideoDubOptions>().Settings);
        services.AddHttpClient<ISpeechSynthesizer, WorkersAiSpeechSynthesizer>((provider, client) =>
            client.Timeout = provider.GetRequiredService<VideoDubOptions>().VoiceTimeout);
        services.AddHttpClient<WorkersAiSpeakerClient>((provider, client) =>
            client.Timeout = provider.GetRequiredService<VideoDubOptions>().PeopleTimeout);

        services.AddSingleton<IDubLog, DubLog>();
        services.AddScoped<SpokenSentences>();
        services.AddScoped<IDubStudio, DubStudio>();
        services.AddScoped<IVideoPeople, VideoPeople>();
        services.AddScoped<IVideoCasts, EfVideoCasts>();
        services.AddScoped<IDubJobs, EfDubJobs>();
        services.AddScoped<IDubQueueStore, EfDubQueueStore>();
        services.AddScoped<DubQueue>();
        services.AddScoped<DubDelivery>();
        services.AddScoped<DubResults>();
        services.AddScoped<DubCasting>();
        services.AddScoped<DubMaking>();
        return services;
    }
}
