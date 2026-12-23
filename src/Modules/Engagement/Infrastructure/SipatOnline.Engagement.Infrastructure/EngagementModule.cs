using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Contracts;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Mutes;
using SipatOnline.Engagement.Infrastructure.Paces;
using SipatOnline.Engagement.Infrastructure.People;
using SipatOnline.Infrastructure;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Engagement.Infrastructure;

/// <summary>The Engagement module (chat, comments and help), one area at a time: each folder says what it needs. The host adds it with one call.</summary>
public static class EngagementModule
{
    public static IServiceCollection AddEngagementModule(this IServiceCollection services)
    {
        services.AddPaces();
        services.AddMutes();
        services.AddChat();
        services.AddComments();
        services.AddVideoLikes();
        services.AddHelp();
        // the copy of one's own data takes what they said here
        services.AddScoped<IPersonWritings, EfPersonWritings>();
        // a training that is deleted takes what was said and liked under its videos
        services.AddScoped<ITrainingTraces, TrainingTraces>();
        services.AddUseCases(typeof(HelpCounters).Assembly);
        return services;
    }
}
