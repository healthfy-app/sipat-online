using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Contracts;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Identity.Infrastructure.Security;

namespace SipatOnline.Identity.Infrastructure;

/// <summary>What the other modules ask about the accounts and the people.</summary>
internal static class ContractServices
{
    public static void AddContracts(this IServiceCollection services)
    {
        services.AddScoped<ICompanyPeople, EfCompanyPeople>();
        services.AddScoped<IAccountContacts, EfAccountContacts>();
        services.AddScoped<IAccountPasswords, AccountPasswords>();
    }
}
