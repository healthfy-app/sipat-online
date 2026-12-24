using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Addresses;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Finance;
using SipatOnline.Tenancy.Application.Letters;
using SipatOnline.Tenancy.Application.Market;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Application.Provisioning;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Application.Visits;
using SipatOnline.Tenancy.Contracts;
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
    public static IServiceCollection AddTenancyModule(this IServiceCollection services)
    {
        // who asks for almost everything here, and the line of what it does
        services.AddScoped<OperationDesk>();
        services.AddAddresses();
        services.AddCompanies();
        services.AddAppearance();
        services.AddCustomers();
        services.AddSiteMail();
        services.AddPayments();
        services.AddSiteOrders();
        services.AddPartners();
        services.AddUseCases(typeof(ListCompanies).Assembly);
        return services;
    }

    /// <summary>Which company an address is of, and whoever works inside a company that is not theirs.</summary>
    private static void AddAddresses(this IServiceCollection services)
    {
        services.AddOptions<TenancyOptions>().BindConfiguration(TenancyOptions.SectionName)
            .Validate(options => options.HostCacheLifetime > TimeSpan.Zero, AboveZero(nameof(TenancyOptions.HostCacheLifetime)))
            .Validate(options => options.HostCacheSize > 0, AboveZero(nameof(TenancyOptions.HostCacheSize)))
            .Validate(options => options.VisitWindow > TimeSpan.Zero, AboveZero(nameof(TenancyOptions.VisitWindow)))
            .ValidateOnStart();
        services.AddSingleton<TenantHostCache>();
        services.AddScoped<ITenantAddresses, CachedTenantAddresses>();
        services.AddSingleton<IPlatformHost, PlatformHost>();
        services.AddSingleton<IPortalAddresses, PortalAddresses>();
        // whether the company opens to them, and the line of who went in
        services.AddSingleton<IRecentVisits, MemoryRecentVisits>();
        services.AddScoped<CompanyVisitJournal>();
    }

    /// <summary>The companies: what each one bought, until when, and who may change it.</summary>
    private static void AddCompanies(this IServiceCollection services)
    {
        services.AddScoped<ITenantStore, EfTenantStore>();
        services.AddScoped<IDatabaseSeed, FirstCompanySeed>();
        services.AddScoped<ICompanyPlans, EfCompanyPlans>();
        services.AddSingleton<CompanyAccessCache>();
        services.AddScoped<ICompanyAccessReader, EfCompanyAccessReader>();
        services.AddScoped<ICompanySettingsStore, EfCompanySettingsStore>();
        services.AddScoped<CompanyDesk>();
        services.AddScoped<ICompanySeats, EfCompanySeats>();
        services.AddScoped<ICompanyFeatureQueries, EfCompanyFeatureQueries>();
        // the last open day, for everybody who moves it: by hand, with a purchase or with a renewal
        services.AddScoped<ICompanyRenewalHistory, EfCompanyRenewalHistory>();
        services.AddScoped<IRenewalCounts, EfRenewalCounts>();
        services.AddScoped<IDatabaseSeed, AccessChangesFromAuditSeed>();
        services.AddScoped<AccessDates>();
        services.AddScoped<ICompanyAudience, CompanyAudience>();
        // who takes care of a company: the accounts are the Identity module's
        services.AddScoped<IInitialClientAdminProvisioner, IdentityCompanyAdministrators>();
    }

    /// <summary>The name, the colours and the pictures of a company.</summary>
    private static void AddAppearance(this IServiceCollection services)
    {
        services.AddScoped<ICompanyBrandingQueries, EfCompanyBrandingQueries>();
        services.AddScoped<ICompanyLooks, CompanyLooks>();
        services.AddScoped<ICompanyAppearanceStore, EfCompanyAppearanceStore>();
        services.AddScoped<ICompanyImages, EfCompanyImages>();
        services.AddScoped<ILogoValidator, PngLogo>();
    }

    /// <summary>Who buys, or may: the quotes of the site, the map of the market, the letters of the operation and the sales it writes down.</summary>
    private static void AddCustomers(this IServiceCollection services)
    {
        // kept by the request, with the e-mail to SIPAT Online asked in the same transaction
        services.AddScoped<IQuoteRequestStore, EfQuoteRequestStore>();
        services.AddSingleton<IQuoteDocument, QuotePdf>();
        services.AddOptions<QuoteCeilingOptions>().BindConfiguration(QuoteCeilingOptions.SectionName)
            .Validate(options => options.IsValid,
                $"{QuoteCeilingOptions.SectionName}: {nameof(QuoteCeilingOptions.CeilingEach)}, {nameof(QuoteCeilingOptions.NoticeCeiling)} and {nameof(QuoteCeilingOptions.CeilingEvery)} must be greater " +
                $"than zero, and {nameof(QuoteCeilingOptions.Ceiling)} not less than {nameof(QuoteCeilingOptions.CeilingEach)}.")
            .ValidateOnStart();
        services.AddSingleton<IQuoteMailCeiling, QuoteMailCeiling>();
        services.AddScoped<IMarketCompanyStore, EfMarketCompanyStore>();
        services.AddScoped<ICompanyLetterStore, EfCompanyLetterStore>();
        services.AddScoped<CompanyLetterOutbox>();
        // the sales written by hand, read beside the site's paid orders
        services.AddScoped<IDirectSaleStore, EfDirectSaleStore>();
        services.AddScoped<IFinanceQueries, EfFinanceQueries>();
    }

    /// <summary>The partners, who sell and take care of companies of their own.</summary>
    private static void AddPartners(this IServiceCollection services)
    {
        services.AddScoped<IPartnerDirectory, EfPartnerDirectory>();
        services.AddScoped<IPartnerQueries, EfPartnerQueries>();
        services.AddScoped<IPartnerReports, EfPartnerReports>();
        services.AddScoped<IPartnerManagerProvisioner, IdentityPartnerManagers>();
        services.AddScoped<PartnerReach>();
        services.AddScoped<ActingPartner>();
        services.AddScoped<NewAddress>();
        services.AddScoped<PartnerApplicationDoor>();
        services.AddOptions<PartnerApplicationOptions>().BindConfiguration(PartnerApplicationOptions.SectionName)
            .Validate(options => options.Ceiling > 0 && options.CeilingEvery > TimeSpan.Zero,
                $"{PartnerApplicationOptions.SectionName}: {nameof(PartnerApplicationOptions.Ceiling)} and " +
                $"{nameof(PartnerApplicationOptions.CeilingEvery)} must be greater than zero.")
            .ValidateOnStart();
        services.AddSingleton<IPartnerApplicationCeiling, PartnerApplicationCeiling>();
    }

    private static string AboveZero(string setting) => $"{TenancyOptions.SectionName}:{setting} must be greater than zero.";
}
