using FluentValidation;
using SipatOnline.BuildingBlocks.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Finance;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Infrastructure.Adapters;
using SipatOnline.Tenancy.Infrastructure.Mail;
using SipatOnline.Tenancy.Infrastructure.Orders;
using SipatOnline.Tenancy.Infrastructure.Persistence;
using SipatOnline.Tenancy.Infrastructure.Quotes;

namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>What the Tenancy module puts in the container: its use cases, its ports and, from its settings, its options.</summary>
public static class TenancyModule
{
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
        AddSiteMail(services, configuration);
        AddSiteOrders(services, configuration);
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
        services.AddSingleton<MailPlainText>();
        services.AddSingleton<MailEnvelope>();
        services.AddSingleton<ISiteMailPost, SmtpSiteMailPost>();
        services.AddScoped<ISiteMailWriter, OrderPaidLetter>();
        services.AddScoped<ISiteMailWriter, OrderSoldLetter>();
        services.AddScoped<ISiteMailWriter, PortalOpenedLetter>();
        services.AddScoped<ISiteMailWriter, QuoteRequestedLetter>();
        services.AddHostedService<SiteMailWorker>();
    }

    /// <summary>The purchases of the site: the order, the gateway that charges it and the company it opens once paid.</summary>
    private static void AddSiteOrders(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AsaasOptions>().Bind(configuration.GetSection(AsaasOptions.SectionName));
        services.AddHttpClient<IPaymentGateway, AsaasPaymentGateway>((provider, client) =>
        {
            var settings = provider.GetRequiredService<IOptions<AsaasOptions>>().Value;
            client.BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = settings.Timeout;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SipatOnline");
            // without validation: the key starts with a $, and its form is Asaas's business
            if (settings.IsOn) client.DefaultRequestHeaders.TryAddWithoutValidation("access_token", settings.ApiKey);
        });
        services.AddSingleton<ISiteOrderTickets, ProtectedOrderTickets>();
        services.AddScoped<ISiteOrderStore, EfSiteOrderStore>();
        services.AddSingleton<IPortalAddresses, PortalAddresses>();
        services.AddScoped<SiteCompanyOpener>();
    }
}
