using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application.Passwords;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Letters;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Boletos;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Application.Quotes;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>
/// The e-mails of SIPAT Online: the queue in the database, who writes each kind, the mail server that takes them and the
/// worker that empties the queue.
/// </summary>
internal static class SiteMailServices
{
    /// <summary>What a wrong value is said to be under: the right name and the one the environments still have.</summary>
    private const string Mail = $"{MailServerOptions.SectionName} (or {MailServerOptions.FormerSectionName})";
    private const string Site = $"{SiteMailOptions.SectionName} (or {SiteMailOptions.FormerSectionName})";

    public static IServiceCollection AddSiteMail(this IServiceCollection services)
    {
        services.AddOptions<MailServerOptions>().BindConfiguration(MailServerOptions.FormerSectionName).BindConfiguration(MailServerOptions.SectionName)
            .Validate(options => options.IsValid,
                $"{Mail}: {nameof(MailServerOptions.Port)} must be a port, and {nameof(MailServerOptions.Timeout)} greater than zero.")
            .ValidateOnStart();
        services.AddOptions<SiteMailOptions>().BindConfiguration(SiteMailOptions.FormerSectionName).BindConfiguration(SiteMailOptions.SectionName)
            .Validate(options => options.HasPace,
                $"{Site}: {nameof(SiteMailOptions.Interval)}, {nameof(SiteMailOptions.Batch)}, {nameof(SiteMailOptions.Hold)}, " +
                $"{nameof(SiteMailOptions.FirstRetry)}, {nameof(SiteMailOptions.Attempts)} and {nameof(SiteMailOptions.Shelf)} must be greater than zero, " +
                $"and {nameof(SiteMailOptions.LongestRetry)} not less than the first.")
            .Validate(options => options.HasTimes,
                $"{Site}: {nameof(SiteMailOptions.RenewalTicketLifetime)} must be greater than zero, and " +
                $"{nameof(SiteMailOptions.WelcomeAfter)} not less.")
            .Validate(options => options.HasAddresses,
                $"{Site}: {nameof(SiteMailOptions.Whatsapp)} and {nameof(SiteMailOptions.ChatAddress)} must be whole addresses, " +
                $"and so must {nameof(SiteMailOptions.SiteUrl)} when there is one.")
            .ValidateOnStart();
        services.AddScoped<ISiteMailOutbox, EfSiteMailOutbox>();
        services.AddSingleton<ISiteMailDesk, SiteMailDesk>();
        services.AddSingleton<MailPage>();
        services.AddSingleton<IMailDrawing>(provider => provider.GetRequiredService<MailPage>());
        services.AddSingleton<MailPlainText>();
        services.AddSingleton<MailEnvelope>();
        services.AddSingleton<ISiteMailPost, SmtpSiteMailPost>();
        services.AddWriters();
        services.AddScoped<IPasswordResetTickets, EfPasswordResetTickets>();
        services.AddScoped<IPasswordLinkMail, EfPasswordLinkMail>();
        services.AddHostedService<SiteMailWorker>();
        return services;
    }

    /// <summary>Who writes each kind of e-mail.</summary>
    private static void AddWriters(this IServiceCollection services)
    {
        services.AddScoped<ISiteMailWriter, OrderPaidLetter>();
        services.AddScoped<ISiteMailWriter, OrderSoldLetter>();
        services.AddScoped<ISiteMailWriter, PortalOpenedLetter>();
        services.AddScoped<ISiteMailWriter, BoletoIssuedLetter>();
        services.AddScoped<ISiteMailWriter, EntryRequestedLetter>();
        services.AddScoped<ISiteMailWriter, QuoteRequestedLetter>();
        services.AddScoped<ISiteMailWriter, QuoteSentLetter>();
        services.AddScoped<ISiteMailWriter, OperatorLetter>();
        services.AddScoped<ISiteMailWriter, PartnerAppliedLetter>();
        services.AddScoped<ISiteMailWriter, PartnerApprovedLetter>();
        services.AddScoped<ISiteMailWriter, PasswordResetLetter>();
    }
}
