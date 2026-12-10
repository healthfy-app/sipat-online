using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Likes;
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
        services.AddOptions<CommentOptions>().BindConfiguration(CommentOptions.SectionName);
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<CommentOptions>>().Value);
        services.AddScoped<CommentReach>();
        services.AddScoped<CommentAuthors>();
        services.AddScoped<CommentTotals>();
        services.AddScoped<ICommentTotals>(provider => provider.GetRequiredService<CommentTotals>());
        services.AddScoped<CommentPageReading>();
        services.AddScoped<CommentDeskReading>();
        services.AddScoped<ICommentQueries, EfCommentQueries>();
        services.AddScoped<ICommentDirectory, EfCommentDirectory>();
        services.AddScoped<ICommentStore, EfCommentStore>();
        services.AddScoped<ICommentReports, EfCommentReports>();
        services.AddScoped<ICommentLikes, EfCommentLikes>();
        services.AddScoped<IMuteList, EfMuteList>();
        services.AddScoped<IBlockedWords, BlockedWords>();
        services.AddScoped<IVideoLikeStore, EfVideoLikeStore>();
        services.AddScoped<IVideoLikeReport, VideoLikeReportService>();
        services.AddScoped<CommentAccess>();
        services.AddScoped<CommentAudit>();
        services.AddScoped<CommentWriting>();
        services.AddScoped<CommentPosting>();
        services.AddScoped<CommentRemoval>();
        services.AddScoped<VideoLikePlace>();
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
