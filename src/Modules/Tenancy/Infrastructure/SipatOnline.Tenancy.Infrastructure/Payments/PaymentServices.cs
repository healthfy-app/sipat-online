using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Infrastructure.Adapters;
using SipatOnline.Tenancy.Infrastructure.Persistence;

namespace SipatOnline.Tenancy.Infrastructure.Payments;

/// <summary>The account the site charges by: its key, sealed, and how it is going.</summary>
internal static class PaymentServices
{
    public static IServiceCollection AddPayments(this IServiceCollection services)
    {
        // without a key, or with one of another size, no account is kept and the site does not charge: there is nothing to refuse at the start
        services.AddOptions<PaymentVaultOptions>().BindConfiguration(PaymentVaultOptions.SectionName);
        services.AddSingleton<PaymentVault>();
        services.AddScoped<IPaymentAccountStore, EfPaymentAccountStore>();
        services.AddScoped<IOperatorPassword, IdentityOperatorPassword>();
        services.AddScoped<PaymentAccountDoor>();
        services.AddScoped<IPaymentPulse, EfPaymentPulse>();
        services.AddScoped<PaymentCheckup>();
        return services;
    }
}
