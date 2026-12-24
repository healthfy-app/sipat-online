using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Boletos;
using SipatOnline.Tenancy.Application.Orders.Buyers;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Infrastructure.Adapters;
using SipatOnline.Tenancy.Infrastructure.Persistence;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The purchases of the site: the order, the gateway that charges it and the company it opens once paid.</summary>
internal static class SiteOrderServices
{
    public static IServiceCollection AddSiteOrders(this IServiceCollection services)
    {
        services.AddGateway();
        services.AddOrders();
        services.AddRenewals();
        services.AddBoletos();
        return services;
    }

    /// <summary>Asaas, which charges the orders.</summary>
    private static void AddGateway(this IServiceCollection services)
    {
        services.AddOptions<AsaasOptions>().BindConfiguration(AsaasOptions.SectionName)
            .Validate(options => options.HasAddresses,
                $"{AsaasOptions.SectionName}: {nameof(AsaasOptions.ApiUrl)} and {nameof(AsaasOptions.TestApiUrl)} must be https addresses.")
            .Validate(options => options.HasChargeTerms,
                $"{AsaasOptions.SectionName}: {nameof(AsaasOptions.Timeout)}, {nameof(AsaasOptions.LargestAnswerBytes)}, {nameof(AsaasOptions.PixLifetime)} and " +
                $"{nameof(AsaasOptions.CardDays)} must be greater than zero.")
            .Validate(options => options.HasWatch,
                $"{AsaasOptions.SectionName}: {nameof(AsaasOptions.WatchEvery)}, {nameof(AsaasOptions.WatchWindow)}, {nameof(AsaasOptions.WatchBatch)}, " +
                $"{nameof(AsaasOptions.BoletoWatchEvery)} and {nameof(AsaasOptions.BoletoWatchWindow)} must be greater than zero.")
            .Validate(options => options.HasBoletoTerms,
                $"{AsaasOptions.SectionName}: {nameof(AsaasOptions.BoletoGraceDays)}, {nameof(AsaasOptions.BoletoLineTries)} and " +
                $"{nameof(AsaasOptions.BoletoLineEvery)} must not be less than zero.")
            .Validate(options => options.HasBoletoCeiling,
                $"{AsaasOptions.SectionName}: {nameof(AsaasOptions.BoletoCeilingEach)} and {nameof(AsaasOptions.BoletoCeilingEvery)} must be greater " +
                $"than zero, and {nameof(AsaasOptions.BoletoCeiling)} not less than {nameof(AsaasOptions.BoletoCeilingEach)}.")
            .ValidateOnStart();
        services.AddHttpClient<AsaasClient>((provider, client) =>
        {
            var asaas = provider.GetRequiredService<IOptions<AsaasOptions>>().Value;
            client.Timeout = asaas.Timeout;
            client.MaxResponseContentBufferSize = asaas.LargestAnswerBytes;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SipatOnline");
        });
        services.AddScoped<IPaymentAccountDesk, AsaasAccountDesk>();
        services.AddScoped<AsaasPaymentGateway>();
        services.AddScoped<IPaymentGateway>(provider => provider.GetRequiredService<AsaasPaymentGateway>());
        services.AddScoped<IBoletoGateway>(provider => provider.GetRequiredService<AsaasPaymentGateway>());
        services.AddScoped<ILooseCharges>(provider => provider.GetRequiredService<AsaasPaymentGateway>());
    }

    private static void AddOrders(this IServiceCollection services)
    {
        services.AddSingleton<SiteAddress>();
        services.AddSingleton<OrderTurns>();
        services.AddScoped<ISiteOrderStore, EfSiteOrderStore>();
        services.AddSingleton<ISiteOrderTickets, ProtectedOrderTickets>();
        services.AddScoped<LastCharge>();
        services.AddScoped<NextCharge>();
        services.AddScoped<PaidOrder>();
        services.AddScoped<SiteKeys>();
        services.AddScoped<SiteCompanyOpener>();
        services.AddSingleton<IPaidTwiceAlarm, LoggedPaidTwiceAlarm>();
        services.AddScoped<IWaitingOrders, EfWaitingOrders>();
        services.AddHostedService<SiteOrderWatch>();
    }

    /// <summary>Who buys again: from the company's panel, from the partner's, or through the common checkout.</summary>
    private static void AddRenewals(this IServiceCollection services)
    {
        // the ticket that takes the checkout to the company, and what the purchase does to it
        services.AddSingleton<IRenewalTickets, ProtectedRenewalTickets>();
        services.AddSingleton<IPartnerTickets, ProtectedPartnerTickets>();
        services.AddScoped<IRenewalContacts, IdentityRenewalContacts>();
        services.AddScoped<ISiteRenewalStore, EfSiteRenewalStore>();
        services.AddScoped<RenewalAccess>();
        // the checkout warns whoever is a customer already, and the operation joins the order to its company
        services.AddScoped<IKnownCompanies, EfKnownCompanies>();
        services.AddScoped<CompanyJoin>();
        services.AddScoped<MadeCompanyOff>();
        services.AddSingleton<IJoinAlarm, LoggedJoinAlarm>();
    }

    /// <summary>What the boletos need beyond any other charge: a ceiling, and the companies that come in before theirs is paid, once the operation says so.</summary>
    private static void AddBoletos(this IServiceCollection services)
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
