using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Infrastructure.Adapters;
using SipatOnline.Tenancy.Infrastructure.Persistence;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The purchases of the site: the order, the gateway that charges it and the company it opens once paid.</summary>
internal static class SiteOrderServices
{
    /// <summary>A boleto is a page or two: an answer larger than this is not one.</summary>
    private const int LargestBoletoFile = 10 * 1024 * 1024;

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
        services.AddScoped<IRenewalContacts, EfRenewalContacts>();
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
