using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Help;
using Microsoft.Extensions.DependencyInjection;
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
        services.AddScoped<HelpRules>();
        services.AddScoped<HelpReading>();
        services.AddScoped<HelpDeskAccess>();
        services.AddScoped<HelpFaqService>();
        services.AddScoped<IHelpFaq>(provider => provider.GetRequiredService<HelpFaqService>());
        services.AddScoped<IHelpRequests, HelpService>();
        services.AddScoped<IHelpDesk, HelpDeskService>();
        services.AddScoped<IHelpSupport, HelpSupportService>();
        services.AddScoped<IHelpOperation, HelpOperationService>();
        return services;
    }
}
