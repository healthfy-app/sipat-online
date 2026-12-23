using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Application.Chat.Platform;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>The chat of a company, its moderation, and what the operation does with every company's.</summary>
internal static class ChatServices
{
    public static IServiceCollection AddChat(this IServiceCollection services)
    {
        services.AddOptions<ChatOptions>().BindConfiguration(ChatOptions.SectionName)
            .Validate(options => options.Kept > TimeSpan.Zero, $"{ChatOptions.SectionName}:{nameof(ChatOptions.Kept)} must be greater than zero.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<ChatOptions>>().Value);

        services.AddScoped<IChatQueries, EfChatQueries>();
        services.AddScoped<IChatDirectory, EfChatDirectory>();
        services.AddScoped<IChatPosts, EfChatPosts>();
        services.AddScoped<IChatPresence, EfChatPresence>();
        services.AddScoped<IChatPace, ChatPace>();
        services.AddScoped<ChatPageReading>();
        services.AddScoped<ChatAccess>();
        services.AddScoped<ChatAudit>();
        services.AddScoped<ChatWriting>();
        services.AddScoped<ChatPosting>();
        services.AddScoped<IRetention, ChatRetention>();
        return services.AddModeration().AddOperation();
    }

    private static IServiceCollection AddModeration(this IServiceCollection services)
    {
        services.AddScoped<ChatModeration>();
        services.AddScoped<ChatModerationReading>();
        services.AddScoped<IChatComplaints, EfChatComplaints>();
        return services.AddScoped<IBlockedWordList, EfBlockedWordList>();
    }

    /// <summary>The switches of the companies, and what was said written to a spreadsheet.</summary>
    private static IServiceCollection AddOperation(this IServiceCollection services)
    {
        services.AddScoped<ChatOperation>();
        services.AddScoped<IChatSwitches, EfChatSwitches>();
        services.AddScoped<IChatArchive, EfChatArchive>();
        services.AddScoped<IChatExportLog, EfChatExportLog>();
        services.AddSingleton<IChatSpreadsheet, ChatWorkbook>();
        return services.AddScoped<ChatExportFiling>();
    }
}
