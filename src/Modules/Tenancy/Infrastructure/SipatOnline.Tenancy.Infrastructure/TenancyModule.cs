using FluentValidation;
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
        services.AddSingleton<IPlatformHost, PlatformHost>();
        services.AddScoped<ITenantStore, EfTenantStore>();
        services.AddScoped<ICompanyPlans, EfCompanyPlans>();
        services.AddScoped<ICompanySettingsStore, EfCompanySettingsStore>();
        services.AddScoped<ICompanyBrandingQueries, EfCompanyBrandingQueries>();
        services.AddScoped<ICompanyAppearanceStore, EfCompanyAppearanceStore>();
        services.AddScoped<ICompanyImages, EfCompanyImages>();
        services.AddScoped<ILogoValidator, PngLogo>();
        services.AddScoped<IValidator<UpdateTenantBrandingRequest>, UpdateTenantBrandingRequestValidator>();
        // the quotes of the site: kept by the request, with the e-mail to SIPAT Online asked in the same transaction
        services.AddScoped<IQuoteRequestStore, EfQuoteRequestStore>();
        services.AddScoped<IMarketCompanyStore, EfMarketCompanyStore>();
        services.AddScoped<ICompanyLetterStore, EfCompanyLetterStore>();
        services.AddScoped<CompanyLetterOutbox>();
        AddSiteMail(services, configuration);
        AddSiteOrders(services, configuration);
        AddSiteBoletos(services);
        // the operation's finance: the sales written by hand, read beside the site's paid orders
        services.AddScoped<IDirectSaleStore, EfDirectSaleStore>();
        services.AddScoped<IFinanceQueries, EfFinanceQueries>();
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
        services.AddHostedService<SiteMailWorker>();
    }

    /// <summary>The purchases of the site: the order, the gateway that charges it and the company it opens once paid.</summary>
    private static void AddSiteOrders(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<PaymentVaultOptions>().Bind(configuration.GetSection(PaymentVaultOptions.SectionName));
        services.AddSingleton<PaymentVault>();
        services.AddScoped<IPaymentAccountStore, EfPaymentAccountStore>();
        services.AddScoped<PaymentAccountDoor>();
        services.AddScoped<IPaymentPulse, EfPaymentPulse>();
        services.AddScoped<PaymentCheckup>();
        services.AddOptions<PicPayOptions>()
            .Bind(configuration.GetSection(PicPayOptions.SectionName))
            .Validate(options => options.WatchEvery > TimeSpan.Zero && options.PixLifetime > TimeSpan.Zero,
                $"{PicPayOptions.SectionName}: {nameof(PicPayOptions.WatchEvery)} and {nameof(PicPayOptions.PixLifetime)} must be greater than zero.")
            // an order waits for a card longer than PicPay is waited for: a second card is never sent while the first may still be charged
            .Validate(options => options.Timeout > TimeSpan.Zero && options.CardHold > options.Timeout * PicPayOptions.CallsOfACard,
                $"{PicPayOptions.SectionName}: {nameof(PicPayOptions.CardHold)} must be longer than {PicPayOptions.CallsOfACard} times " +
                $"{nameof(PicPayOptions.Timeout)}, which must be greater than zero.")
            .Validate(options => options.CardCeilingEach > 0 && options.CardCeiling >= options.CardCeilingEach && options.CardCeilingEvery > TimeSpan.Zero,
                $"{PicPayOptions.SectionName}: {nameof(PicPayOptions.CardCeilingEach)} and {nameof(PicPayOptions.CardCeilingEvery)} must be greater " +
                $"than zero, and {nameof(PicPayOptions.CardCeiling)} not less than {nameof(PicPayOptions.CardCeilingEach)}.")
            .ValidateOnStart();
        services.AddSingleton<PicPayTokens>();
        services.AddHttpClient<PicPayClient>((provider, client) =>
        {
            client.Timeout = provider.GetRequiredService<IOptions<PicPayOptions>>().Value.Timeout;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SipatOnline");
        });
        services.AddSingleton<SiteAddress>();
        services.AddScoped<PicPayCards>();
        services.AddScoped<PicPayPaymentGateway>();
        services.AddScoped<IPaymentGateway, PicPaySiteGateway>();
        services.AddScoped<LastCharge>();
        services.AddScoped<NextCharge>();
        services.AddScoped<PaidOrder>();
        services.AddScoped<SiteKeys>();
        services.AddScoped<ICardAttempts, EfCardAttempts>();
        services.AddSingleton<ICardCeiling, CardCeiling>();
        services.AddSingleton<IPaidTwiceAlarm, LoggedPaidTwiceAlarm>();
        services.AddScoped<IWaitingOrders, EfWaitingOrders>();
        services.AddHostedService<SiteOrderWatch>();
        services.AddSingleton<ISiteOrderTickets, ProtectedOrderTickets>();
        services.AddScoped<ISiteOrderStore, EfSiteOrderStore>();
        services.AddSingleton<IPortalAddresses, PortalAddresses>();
        services.AddScoped<SiteCompanyOpener>();
    }

    /// <summary>
    /// The boletos, a product of PicPay apart from the Pix and the card, and the companies that come in before the boleto is
    /// paid, once the operation says so.
    /// </summary>
    private static void AddSiteBoletos(IServiceCollection services)
    {
        services.AddOptions<PicPayOptions>()
            .Validate(options => options.BoletoWatchEvery > TimeSpan.Zero && options.BoletoGraceDays >= 0,
                $"{PicPayOptions.SectionName}: {nameof(PicPayOptions.BoletoWatchEvery)} must be greater than zero, and {nameof(PicPayOptions.BoletoGraceDays)} not less.")
            .Validate(options => options.BoletoCeilingEach > 0 && options.BoletoCeiling >= options.BoletoCeilingEach && options.BoletoCeilingEvery > TimeSpan.Zero,
                $"{PicPayOptions.SectionName}: {nameof(PicPayOptions.BoletoCeilingEach)} and {nameof(PicPayOptions.BoletoCeilingEvery)} must be greater " +
                $"than zero, and {nameof(PicPayOptions.BoletoCeiling)} not less than {nameof(PicPayOptions.BoletoCeilingEach)}.");
        services.AddScoped<IBoletoAccountStore, EfBoletoAccountStore>();
        services.AddScoped<IBoletoPulse, EfBoletoPulse>();
        services.AddScoped<BoletoCheckup>();
        services.AddSingleton<PicPayBoletoTokens>();
        services.AddSingleton<PicPayBoletoPress>();
        services.AddHttpClient<PicPayBoletoClient>((provider, client) =>
        {
            client.Timeout = provider.GetRequiredService<IOptions<PicPayOptions>>().Value.Timeout;
            client.MaxResponseContentBufferSize = LargestBoletoFile;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SipatOnline");
        });
        services.AddScoped<PicPayBoletos>();
        services.AddScoped<IBoletoGateway>(provider => provider.GetRequiredService<PicPayBoletos>());
        services.AddScoped<ILooseBoletos>(provider => provider.GetRequiredService<PicPayBoletos>());
        services.AddScoped<LeftCharges>();
        services.AddSingleton<IBoletoCeiling, BoletoCeiling>();
        services.AddScoped<ISiteEntryStore, EfSiteEntryStore>();
        services.AddScoped<EntryDoor>();
        services.AddScoped<EntryDesk>();
    }
}
