using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Passwords;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Faq;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>The requests for help, the frequent questions, and the sides someone may be at.</summary>
internal static class HelpServices
{
    public static IServiceCollection AddHelp(this IServiceCollection services)
    {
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
        services.AddScoped<IWritingPace, SharedWritingPace>();
        services.AddScoped<HelpAccess>();
        services.AddScoped<HelpAudit>();
        services.AddScoped<HelpWriting>();
        services.AddScoped<HelpRecords>();
        services.AddScoped<HelpOpening>();
        services.AddScoped<HelpConversation>();
        // someone with no e-mail who forgot the password asks for help
        services.AddScoped<IPasswordHelp, PasswordHelp>();
        services.AddScoped<IRetention, HelpRetention>();
        return services.AddQuestions().AddCounters();
    }

    private static IServiceCollection AddQuestions(this IServiceCollection services)
    {
        services.AddScoped<IFaqStore, EfFaqStore>();
        return services.AddScoped<FaqReading>();
    }

    /// <summary>A person asking, the administration answering them, the administration asking the operation, and the operation answering.</summary>
    private static IServiceCollection AddCounters(this IServiceCollection services)
    {
        services.AddScoped<IHelpCounter, PersonCounter>();
        services.AddScoped<IHelpCounter, DeskCounter>();
        services.AddScoped<IHelpCounter, SupportCounter>();
        services.AddScoped<IHelpCounter, OperationCounter>();
        return services.AddScoped<HelpCounters>();
    }
}
