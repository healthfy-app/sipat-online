using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Help;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Faq;
using SipatOnline.Infrastructure;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Help;

namespace SipatOnline.Engagement.Infrastructure;

/// <summary>Everything the Engagement module (chat, comments and help) needs in the container. The host adds it with one call.</summary>
public static class EngagementModule
{
    public static IServiceCollection AddEngagementModule(this IServiceCollection services)
    {
        services.AddScoped<ChatService>();
        services.AddScoped<ChatAdministrationService>();
        services.AddScoped<ChatExportService>();
        services.AddHostedService<ChatRetentionWorker>();
        services.AddScoped<CommentRules>();
        services.AddScoped<ICommentThreads, CommentService>();
        services.AddScoped<IVideoLikes, VideoLikeService>();
        services.AddScoped<IVideoLikeReport, VideoLikeReportService>();
        services.AddScoped<CommentModerationService>();
        services.AddScoped<ICommentModeration>(provider => provider.GetRequiredService<CommentModerationService>());
        services.AddScoped<ICommentPeople>(provider => provider.GetRequiredService<CommentModerationService>());
        services.AddOptions<HelpOptions>().BindConfiguration(HelpOptions.SectionName);
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<HelpOptions>>().Value);
        services.AddScoped<HelpReach>();
        services.AddScoped<HelpReading>();
        services.AddScoped<HelpChannelReading>();
        services.AddScoped<IHelpRequestStore, EfHelpRequestStore>();
        services.AddScoped<IHelpEntryStore, EfHelpEntryStore>();
        services.AddScoped<IHelpQueries, EfHelpQueries>();
        services.AddScoped<IHelpDirectory, EfHelpDirectory>();
        services.AddScoped<IFaqStore, EfFaqStore>();
        services.AddScoped<IWritingPace, ChatWritingPace>();
        services.AddScoped<HelpAccess>();
        services.AddScoped<HelpAudit>();
        services.AddScoped<HelpWriting>();
        services.AddScoped<HelpRecords>();
        services.AddScoped<HelpOpening>();
        services.AddScoped<HelpConversation>();
        services.AddScoped<FaqReading>();
        services.AddScoped<IHelpCounter, PersonCounter>();
        services.AddScoped<IHelpCounter, DeskCounter>();
        services.AddScoped<IHelpCounter, SupportCounter>();
        services.AddScoped<IHelpCounter, OperationCounter>();
        services.AddScoped<HelpCounters>();
        services.AddUseCases(typeof(HelpCounters).Assembly);
        return services;
    }
}
