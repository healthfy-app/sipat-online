using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Application.Chat.Platform;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Likes;
using SipatOnline.Engagement.Application.Help;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Faq;
using SipatOnline.Engagement.Contracts;
using SipatOnline.Infrastructure;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.People;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Engagement.Infrastructure;

/// <summary>Everything the Engagement module (chat, comments and help) needs in the container. The host adds it with one call.</summary>
public static class EngagementModule
{
    public static IServiceCollection AddEngagementModule(this IServiceCollection services)
    {
        services.AddOptions<ChatOptions>().BindConfiguration(ChatOptions.SectionName)
            .Validate(options => options.Kept > TimeSpan.Zero, $"{ChatOptions.SectionName}:{nameof(ChatOptions.Kept)} must be greater than zero.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<ChatOptions>>().Value);
        services.AddScoped<ChatModeration>();
        services.AddScoped<ChatPageReading>();
        services.AddScoped<ChatModerationReading>();
        services.AddScoped<IChatQueries, EfChatQueries>();
        services.AddScoped<IChatDirectory, EfChatDirectory>();
        services.AddScoped<IChatPosts, EfChatPosts>();
        services.AddScoped<IChatComplaints, EfChatComplaints>();
        services.AddScoped<IChatPresence, EfChatPresence>();
        services.AddScoped<IChatPace, ChatPace>();
        services.AddScoped<IChatSwitches, EfChatSwitches>();
        services.AddScoped<IBlockedWordList, EfBlockedWordList>();
        services.AddScoped<IChatArchive, EfChatArchive>();
        services.AddScoped<IChatExportLog, EfChatExportLog>();
        services.AddSingleton<IChatSpreadsheet, ChatWorkbook>();
        services.AddScoped<ChatAccess>();
        services.AddScoped<ChatAudit>();
        services.AddScoped<ChatOperation>();
        services.AddScoped<ChatWriting>();
        services.AddScoped<ChatPosting>();
        services.AddScoped<ChatExportFiling>();
        services.AddScoped<IRetention, ChatRetention>();
        services.AddOptions<CommentOptions>().BindConfiguration(CommentOptions.SectionName);
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<CommentOptions>>().Value);
        services.AddScoped<CommentReach>();
        services.AddScoped<CommentAuthors>();
        services.AddScoped<CommentTotals>();
        services.AddScoped<ICommentTotals>(provider => provider.GetRequiredService<CommentTotals>());
        services.AddScoped<CommentPageReading>();
        services.AddScoped<CommentDeskReading>();
        services.AddScoped<ICommentQueries, EfCommentQueries>();
        services.AddScoped<ICompanyCommentsReport, CompanyCommentsReport>();
        services.AddScoped<ICommentDirectory, EfCommentDirectory>();
        services.AddScoped<ICommentStore, EfCommentStore>();
        services.AddScoped<ICommentReports, EfCommentReports>();
        services.AddScoped<ICommentLikes, EfCommentLikes>();
        services.AddScoped<IMuteList, EfMuteList>();
        services.AddOptions<BlockedWordOptions>().BindConfiguration(BlockedWordOptions.SectionName)
            .Validate(options => options.IsValid, $"{BlockedWordOptions.SectionName}:{nameof(BlockedWordOptions.Kept)} must be greater than zero.")
            .ValidateOnStart();
        services.AddScoped<IBlockedWords, BlockedWords>();
        services.AddScoped<IVideoLikeStore, EfVideoLikeStore>();
        services.AddScoped<IVideoLikeReport, VideoLikeReportService>();
        services.AddScoped<CommentAccess>();
        services.AddScoped<CommentAudit>();
        services.AddScoped<CommentWriting>();
        services.AddScoped<CommentPosting>();
        services.AddScoped<CommentRemoval>();
        services.AddScoped<VideoLikePlace>();
        // a training that is deleted takes what was said and liked under its videos
        services.AddScoped<ITrainingTraces, TrainingTraces>();
        services.AddScoped<IRetention, CommentRetention>();
        services.AddOptions<HelpOptions>().BindConfiguration(HelpOptions.SectionName)
            .Validate(options => options.Kept > TimeSpan.Zero && options.Quiet > TimeSpan.Zero,
                $"{HelpOptions.SectionName}: {nameof(HelpOptions.Kept)} and {nameof(HelpOptions.Quiet)} must be greater than zero.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<HelpOptions>>().Value);
        services.AddScoped<HelpReach>();
        services.AddScoped<HelpReading>();
        services.AddScoped<HelpChannelReading>();
        services.AddScoped<IHelpRequestStore, EfHelpRequestStore>();
        services.AddScoped<IHelpEntryStore, EfHelpEntryStore>();
        services.AddScoped<IHelpQueries, EfHelpQueries>();
        services.AddScoped<IHelpDirectory, EfHelpDirectory>();
        services.AddScoped<IFaqStore, EfFaqStore>();
        services.AddScoped<IWritingPace, SharedWritingPace>();
        services.AddScoped<HelpAccess>();
        services.AddScoped<HelpAudit>();
        services.AddScoped<HelpWriting>();
        services.AddScoped<HelpRecords>();
        services.AddScoped<HelpOpening>();
        services.AddScoped<SipatOnline.BuildingBlocks.Application.Passwords.IPasswordHelp, PasswordHelp>();
        services.AddScoped<HelpConversation>();
        services.AddScoped<FaqReading>();
        services.AddScoped<IHelpCounter, PersonCounter>();
        services.AddScoped<IHelpCounter, DeskCounter>();
        services.AddScoped<IHelpCounter, SupportCounter>();
        services.AddScoped<IHelpCounter, OperationCounter>();
        services.AddScoped<HelpCounters>();
        services.AddScoped<IRetention, HelpRetention>();
        // the copy of one's own data takes what they said here
        services.AddScoped<IPersonWritings, EfPersonWritings>();
        services.AddUseCases(typeof(HelpCounters).Assembly);
        return services;
    }
}
