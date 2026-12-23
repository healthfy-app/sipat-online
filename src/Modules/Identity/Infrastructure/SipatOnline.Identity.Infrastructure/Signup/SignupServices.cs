using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Identity.Application.Signup.Roster;
using SipatOnline.Identity.Infrastructure.Adapters;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Identity.Infrastructure.Security;

namespace SipatOnline.Identity.Infrastructure.Signup;

/// <summary>The signup by a company's link or by its login page: the public page, the links, who is waiting and the HR list.</summary>
internal static class SignupServices
{
    public static IServiceCollection AddSignup(this IServiceCollection services)
    {
        services.AddOptions<SignupOptions>().BindConfiguration(SignupOptions.SectionName)
            .Validate(options => options.AvailabilityKept > TimeSpan.Zero,
                $"{SignupOptions.SectionName}:{nameof(SignupOptions.AvailabilityKept)} must be greater than zero.")
            .Validate(options => options.PendingKept > TimeSpan.Zero && options.RefusedKept > TimeSpan.Zero,
                $"{SignupOptions.SectionName}: {nameof(SignupOptions.PendingKept)} and {nameof(SignupOptions.RefusedKept)} must be greater than zero.")
            .ValidateOnStart();
        services.AddOptions<SignupLimitOptions>().BindConfiguration(SignupLimitOptions.SectionName)
            .Validate(options => options.IsValid, $"{SignupLimitOptions.SectionName}: every limit must be greater than zero.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<SignupLimitOptions>>().Value);
        services.AddSignupEntry();
        services.AddSignupLinks();
        services.AddSignupDesk();
        return services;
    }

    /// <summary>The page whoever has the link opens: what it asks, who may come in at once and who waits.</summary>
    private static void AddSignupEntry(this IServiceCollection services)
    {
        services.AddScoped<IPendingSignups, PendingSignups>();
        services.AddScoped<ISignupLinks, EfSignupLinks>();
        services.AddScoped<ISignupPlaceChecks, EfSignupPlaceChecks>();
        services.AddScoped<ISignupDirectory, EfSignupDirectory>();
        services.AddScoped<ISignupRequestQueries, EfSignupRequestQueries>();
        services.AddScoped<ISignupEntryStore, EfSignupEntryStore>();
        services.AddScoped<ISignupArrival, LearningSignupArrival>();
        services.AddScoped<SignupAccounts>();
        services.AddScoped<SignupLinkFinder>();
        services.AddScoped<SignupRefusalCounter>();
        services.AddScoped<SignupFormReader>();
        services.AddScoped<SignupPersonCheck>();
        services.AddScoped<SignupScreening>();
        services.AddScoped<SignupReceipts>();
        services.AddScoped<SignupEntryWriter>();
        services.AddScoped<SignupEnrollment>();
        services.AddScoped<SignupFreeLogins>();
    }

    /// <summary>The links a company gives out, and the door on its login page.</summary>
    private static void AddSignupLinks(this IServiceCollection services)
    {
        services.AddScoped<ISignupLinkStore, EfSignupLinkStore>();
        services.AddScoped<ISignupDeskQueries, EfSignupDeskQueries>();
        services.AddScoped<ISignupKeySeal, DataProtectionSignupKeySeal>();
        services.AddScoped<SignupLinkEditor>();
        services.AddScoped<SignupLinkKeys>();
        services.AddScoped<SignupLinkViews>();
        services.AddScoped<SignupLinkHistory>();
        services.AddScoped<SignupLinkAccess>();
        services.AddScoped<SignupLinkSaver>();
    }

    /// <summary>Who is waiting, and whoever lets them in or not.</summary>
    private static void AddSignupDesk(this IServiceCollection services)
    {
        services.AddScoped<ISignupQueueQueries, EfSignupQueueQueries>();
        services.AddScoped<ISignupDecisionStore, EfSignupDecisionStore>();
        services.AddScoped<ISignupCorrectionStore, EfSignupCorrectionStore>();
        services.AddScoped<ISignupSeats, TenancySignupSeats>();
        services.AddScoped<ISignupAdmissions, LearningSignupAdmissions>();
        services.AddScoped<ISignupRosterStore, EfSignupRosterStore>();
        services.AddScoped<SignupAlerts>();
        services.AddScoped<SignupDeskHistory>();
        services.AddScoped<SignupApproval>();
        services.AddScoped<IRetention, SignupRetention>();
    }
}
