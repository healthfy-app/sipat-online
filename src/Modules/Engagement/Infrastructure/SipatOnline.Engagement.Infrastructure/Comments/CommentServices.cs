using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Likes;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Engagement.Application.Comments.Observation;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>What people say under the videos, and who reads and answers it.</summary>
internal static class CommentServices
{
    public static IServiceCollection AddComments(this IServiceCollection services)
    {
        services.AddOptions<CommentOptions>().BindConfiguration(CommentOptions.SectionName)
            .Validate(options => options.IsValid, $"{CommentOptions.SectionName}: every time and every limit must be positive.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<CommentOptions>>().Value);
        services.AddOptions<BlockedWordOptions>().BindConfiguration(BlockedWordOptions.SectionName)
            .Validate(options => options.IsValid, $"{BlockedWordOptions.SectionName}:{nameof(BlockedWordOptions.Kept)} must be greater than zero.")
            .ValidateOnStart();

        services.AddScoped<CommentReach>();
        services.AddScoped<CommentAuthors>();
        services.AddScoped<CommentTotals>();
        services.AddScoped<ICommentTotals>(provider => provider.GetRequiredService<CommentTotals>());
        services.AddScoped<CommentPageReading>();
        services.AddScoped<CommentDeskFactsReading>();
        services.AddScoped<CommentDeskReading>();
        services.AddScoped<ICommentQueries, EfCommentQueries>();
        services.AddScoped<ICompanyCommentsReport, CompanyCommentsReport>();
        services.AddScoped<ICommentDirectory, EfCommentDirectory>();
        services.AddScoped<IOpenVideos, EfCommentDirectory>();
        services.AddScoped<ObservedVideos>();
        services.AddScoped<ICommentStore, EfCommentStore>();
        services.AddScoped<ICommentReports, EfCommentReports>();
        services.AddScoped<ICommentLikes, EfCommentLikes>();
        services.AddScoped<IBlockedWords, BlockedWords>();
        services.AddScoped<CommentWindow>();
        services.AddScoped<CommentAccess>();
        services.AddScoped<CommentWriting>();
        services.AddScoped<CommentPosting>();
        services.AddScoped<CommentChanges>();
        services.AddScoped<CommentRemoval>();
        return services.AddScoped<IRetention, CommentRetention>();
    }
}
