using SipatOnline.BuildingBlocks.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Finance;
using SipatOnline.Tenancy.Application.Letters;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Market;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Application.Provisioning;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Infrastructure.Adapters;
using SipatOnline.Tenancy.Infrastructure.Mail;
using SipatOnline.Tenancy.Infrastructure.Orders;
using SipatOnline.Tenancy.Infrastructure.Payments;
using SipatOnline.Tenancy.Infrastructure.Persistence;
using SipatOnline.Tenancy.Infrastructure.Quotes;

namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>What the Tenancy module puts in the container: its use cases, its ports and, from its settings, its options.</summary>
public static class TenancyModule
{
    /// <summary>A boleto is a page or two: an answer larger than this is not one.</summary>
    private const int LargestBoletoFile = 10 * 1024 * 1024;

    public static IServiceCollection AddTenancyModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<TenancyOptions>()
            .Bind(configuration.GetSection(TenancyOptions.SectionName))
            .Validate(options => options.HostCacheLifetime > TimeSpan.Zero,
                $"{TenancyOptions.SectionName}:{nameof(TenancyOptions.HostCacheLifetime)} must be greater than zero.")
            .ValidateOnStart();
        services.AddSingleton<TenantHostCache>();
        services.AddSingleton<CompanyAccessCache>();
        services.AddSingleton<IPlatformHost, PlatformHost>();
        services.AddScoped<ITenantStore, EfTenantStore>();
        services.AddScoped<ICompanyPlans, EfCompanyPlans>();
        services.AddScoped<ICompanyAccessReader, EfCompanyAccessReader>();
        // every door that changes a training asks it whether the training ended, or would end after the company's last day
        services.AddScoped<TrainingWindow>();
        services.AddScoped<ICompanySettingsStore, EfCompanySettingsStore>();
        services.AddScoped<ICompanyFeatureQueries, EfCompanyFeatureQueries>();
        services.AddScoped<ICompanyRenewalHistory, EfCompanyRenewalHistory>();
        services.AddScoped<ICompanyBrandingQueries, EfCompanyBrandingQueries>();
        services.AddScoped<ICompanyAppearanceStore, EfCompanyAppearanceStore>();
        services.AddScoped<ICompanyImages, EfCompanyImages>();
        services.AddScoped<ILogoValidator, PngLogo>();
        // who takes care of a company or of a partner: the accounts are the Identity module's
        services.AddScoped<IInitialClientAdminProvisioner, IdentityCompanyAdministrators>();
        services.AddScoped<SipatOnline.Tenancy.Application.Partners.IPartnerManagerProvisioner, IdentityPartnerManagers>();
        // the quotes of the site: kept by the request, with the e-mail to SIPAT Online asked in the same transaction
        services.AddScoped<IQuoteRequestStore, EfQuoteRequestStore>();
        services.AddOptions<QuoteCeilingOptions>()
            .BindConfiguration(QuoteCeilingOptions.SectionName)
            .Validate(options => options.IsValid,
                $"{QuoteCeilingOptions.SectionName}: {nameof(QuoteCeilingOptions.CeilingEach)}, {nameof(QuoteCeilingOptions.NoticeCeiling)} and {nameof(QuoteCeilingOptions.CeilingEvery)} must be greater " +
                $"than zero, and {nameof(QuoteCeilingOptions.Ceiling)} not less than {nameof(QuoteCeilingOptions.CeilingEach)}.")
            .ValidateOnStart();
        services.AddSingleton<IQuoteMailCeiling, QuoteMailCeiling>();
        services.AddScoped<IMarketCompanyStore, EfMarketCompanyStore>();
        services.AddScoped<ICompanyLetterStore, EfCompanyLetterStore>();
        services.AddScoped<CompanyLetterOutbox>();
        AddSiteMail(services, configuration);
        AddSiteOrders(services, configuration);
        AddSiteBoletos(services);
        // the operation's finance: the sales written by hand, read beside the site's paid orders
        services.AddScoped<IDirectSaleStore, EfDirectSaleStore>();
        services.AddScoped<IFinanceQueries, EfFinanceQueries>();
        services.AddScoped<SipatOnline.Tenancy.Application.Partners.IPartnerQueries, SipatOnline.Infrastructure.Tenancy.EfPartnerQueries>();
        services.AddScoped<SipatOnline.Tenancy.Application.Partners.PartnerDesk>();
        services.AddScoped<SipatOnline.Tenancy.Application.Partners.PartnerReach>();
        services.AddScoped<SipatOnline.Tenancy.Application.Partners.ActingPartner>();
        services.AddScoped<SipatOnline.Tenancy.Application.Partners.NewAddress>();
        services.AddOptions<PartnerApplicationOptions>()
            .Bind(configuration.GetSection(PartnerApplicationOptions.SectionName))
            .Validate(options => options.Ceiling > 0 && options.CeilingEvery.Ticks > 0,
                $"{PartnerApplicationOptions.SectionName}: {nameof(PartnerApplicationOptions.Ceiling)} and " +
                $"{nameof(PartnerApplicationOptions.CeilingEvery)} must be greater than zero.")
            .ValidateOnStart();
        services.AddSingleton<SipatOnline.Tenancy.Application.Partners.IPartnerApplicationCeiling, PartnerApplicationCeiling>();
        services.AddScoped<SipatOnline.BuildingBlocks.Application.ICompanyAudience, SipatOnline.Tenancy.Application.Companies.CompanyAudience>();
        services.AddScoped<SipatOnline.Tenancy.Application.Partners.IPartnerReports, SipatOnline.Infrastructure.Tenancy.EfPartnerReports>();
        services.AddUseCases(typeof(ListCompanies).Assembly);
        return services;
    }

    /// <summary>
    /// The e-mails of the site: the queue in the database, who writes each kind, the mail server that takes them and the
    /// worker that empties the queue.
    /// </summary>
    private static void AddSiteMail(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<QuoteMailOptions>().Bind(configuration.GetSection(QuoteMailOptions.SectionName));
        services.AddOptions<SiteMailOptions>()
            .Bind(configuration.GetSection(SiteMailOptions.SectionName))
            .Validate(options => options.Interval > TimeSpan.Zero && options.Batch > 0,
                $"{SiteMailOptions.SectionName}: {nameof(SiteMailOptions.Interval)} and {nameof(SiteMailOptions.Batch)} must be greater than zero.")
            .Validate(options => options.RenewalTicketLifetime > TimeSpan.Zero,
                $"{SiteMailOptions.SectionName}: {nameof(SiteMailOptions.RenewalTicketLifetime)} must be greater than zero.")
            .ValidateOnStart();
        services.AddScoped<ISiteMailOutbox, EfSiteMailOutbox>();
        services.AddSingleton<ISiteMailDesk, SiteMailDesk>();
        services.AddSingleton<MailPage>();
        services.AddSingleton<IMailDrawing>(provider => provider.GetRequiredService<MailPage>());
        services.AddSingleton<MailPlainText>();
        services.AddSingleton<MailEnvelope>();
        services.AddSingleton<ISiteMailPost, SmtpSiteMailPost>();
        services.AddSingleton<IQuoteDocument, QuotePdf>();
        services.AddScoped<ISiteMailWriter, OrderPaidLetter>();
        services.AddScoped<ISiteMailWriter, OrderSoldLetter>();
        services.AddScoped<ISiteMailWriter, PortalOpenedLetter>();
        services.AddScoped<ISiteMailWriter, BoletoIssuedLetter>();
        services.AddScoped<ISiteMailWriter, EntryRequestedLetter>();
        services.AddScoped<ISiteMailWriter, QuoteRequestedLetter>();
        services.AddScoped<ISiteMailWriter, QuoteSentLetter>();
        services.AddScoped<ISiteMailWriter, CompanyLetterWriter>();
        services.AddScoped<ISiteMailWriter, SipatOnline.Tenancy.Application.Partners.PartnerAppliedLetter>();
        services.AddScoped<ISiteMailWriter, SipatOnline.Tenancy.Application.Partners.PartnerApprovedLetter>();
        services.AddScoped<ISiteMailWriter, PasswordResetLetter>();
        services.AddScoped<IPasswordResetTickets, EfPasswordResetTickets>();
        services.AddScoped<SipatOnline.BuildingBlocks.Application.Passwords.IPasswordLinkMail, EfPasswordLinkMail>();
        services.AddHostedService<SiteMailWorker>();
    }

    /// <summary>The purchases of the site: the order, the gateway that charges it and the company it opens once paid.</summary>
    private static void AddSiteOrders(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<PaymentVaultOptions>().Bind(configuration.GetSection(PaymentVaultOptions.SectionName));
        services.AddSingleton<PaymentVault>();
        services.AddScoped<IPaymentAccountStore, EfPaymentAccountStore>();
        services.AddScoped<IOperatorPassword, IdentityOperatorPassword>();
        services.AddScoped<PaymentAccountDoor>();
        services.AddScoped<IPaymentPulse, EfPaymentPulse>();
        services.AddScoped<PaymentCheckup>();
        services.AddOptions<AsaasOptions>()
            .Bind(configuration.GetSection(AsaasOptions.SectionName))
            .Validate(options => options.Timeout > TimeSpan.Zero && options.WatchEvery > TimeSpan.Zero && options.PixLifetime > TimeSpan.Zero && options.CardDays > 0,
                $"{AsaasOptions.SectionName}: {nameof(AsaasOptions.Timeout)}, {nameof(AsaasOptions.WatchEvery)}, {nameof(AsaasOptions.PixLifetime)} and " +
                $"{nameof(AsaasOptions.CardDays)} must be greater than zero.")
            .Validate(options => options.BoletoWatchEvery > TimeSpan.Zero && options.BoletoGraceDays >= 0,
                $"{AsaasOptions.SectionName}: {nameof(AsaasOptions.BoletoWatchEvery)} must be greater than zero, and {nameof(AsaasOptions.BoletoGraceDays)} not less.")
            .Validate(options => options.BoletoCeilingEach > 0 && options.BoletoCeiling >= options.BoletoCeilingEach && options.BoletoCeilingEvery > TimeSpan.Zero,
                $"{AsaasOptions.SectionName}: {nameof(AsaasOptions.BoletoCeilingEach)} and {nameof(AsaasOptions.BoletoCeilingEvery)} must be greater " +
                $"than zero, and {nameof(AsaasOptions.BoletoCeiling)} not less than {nameof(AsaasOptions.BoletoCeilingEach)}.")
            .ValidateOnStart();
        services.AddHttpClient<AsaasClient>((provider, client) =>
        {
            client.Timeout = provider.GetRequiredService<IOptions<AsaasOptions>>().Value.Timeout;
            client.MaxResponseContentBufferSize = LargestBoletoFile;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SipatOnline");
        });
        services.AddSingleton<SiteAddress>();
        services.AddSingleton<OrderTurns>();
        services.AddScoped<IPaymentAccountDesk, AsaasAccountDesk>();
        services.AddScoped<AsaasPaymentGateway>();
        services.AddScoped<IPaymentGateway>(provider => provider.GetRequiredService<AsaasPaymentGateway>());
        services.AddScoped<IBoletoGateway>(provider => provider.GetRequiredService<AsaasPaymentGateway>());
        services.AddScoped<ILooseCharges>(provider => provider.GetRequiredService<AsaasPaymentGateway>());
        services.AddScoped<LastCharge>();
        services.AddScoped<NextCharge>();
        services.AddScoped<PaidOrder>();
        services.AddScoped<SiteKeys>();
        services.AddSingleton<IPaidTwiceAlarm, LoggedPaidTwiceAlarm>();
        services.AddScoped<IWaitingOrders, EfWaitingOrders>();
        services.AddHostedService<SiteOrderWatch>();
        services.AddSingleton<ISiteOrderTickets, ProtectedOrderTickets>();
        // another SIPAT of a company, bought from its panel: the ticket that takes the checkout to it, and what it does to the company
        services.AddSingleton<IRenewalTickets, ProtectedRenewalTickets>();
        services.AddSingleton<IPartnerTickets, ProtectedPartnerTickets>();
        services.AddScoped<IRenewalContacts, EfRenewalContacts>();
        services.AddScoped<ISiteRenewalStore, EfSiteRenewalStore>();
        services.AddScoped<RenewalAccess>();
        // a customer who buys again through the common checkout: the checkout warns, and the operation joins the order to its company
        services.AddScoped<IKnownCompanies, EfKnownCompanies>();
        services.AddScoped<CompanyJoin>();
        services.AddScoped<MadeCompanyOff>();
        services.AddSingleton<IJoinAlarm, LoggedJoinAlarm>();
        services.AddScoped<ISiteOrderStore, EfSiteOrderStore>();
        services.AddSingleton<IPortalAddresses, PortalAddresses>();
        services.AddScoped<SiteCompanyOpener>();
    }

    /// <summary>What the boletos need beyond any other charge: a ceiling, and the companies that come in before theirs is paid, once the operation says so.</summary>
    private static void AddSiteBoletos(IServiceCollection services)
    {
        services.AddScoped<LeftCharges>();
        services.AddSingleton<IBoletoCeiling, BoletoCeiling>();
        services.AddScoped<ISiteEntryStore, EfSiteEntryStore>();
        services.AddScoped<CompanySwitch>();
        services.AddScoped<EntryDoor>();
        services.AddScoped<EntryDesk>();
        services.AddScoped<EntryLines>();
    }
}
