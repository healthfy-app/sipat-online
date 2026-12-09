using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Credentials;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Infrastructure.Adapters;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Identity.Infrastructure.Queries;
using SipatOnline.Infrastructure;

namespace SipatOnline.Identity.Infrastructure;

/// <summary>The people's accounts: the use cases, the stores behind them and what they ask of the other modules.</summary>
public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services)
    {
        services.AddScoped<IUserAccountStore, EfUserAccountStore>();
        services.AddScoped<IUserSignInService, AspNetUserSignInService>();
        services.AddScoped<ICompanyPeopleStore, EfCompanyPeopleStore>();
        services.AddScoped<ICredentialStore, EfCredentialStore>();
        services.AddScoped<ICompanyAccountStore, EfCompanyAccountStore>();
        services.AddScoped<ICoordinationStore, EfCoordinationStore>();
        services.AddScoped<ICompanyTeamQueries, EfCompanyTeamQueries>();
        services.AddScoped<IParticipantArrival, LearningParticipantArrival>();
        services.AddScoped<UserAccess>();
        services.AddScoped<UserJournal>();
        services.AddScoped<ManagedUsers>();
        services.AddScoped<CompanyPeopleAccess>();
        services.AddScoped<IValidator<ProvisionUserRequest>, ProvisionUserRequestValidator>();
        services.AddScoped<IValidator<ListUsersRequest>, ListUsersRequestValidator>();
        services.AddScoped<IValidator<ListParticipantsRequest>, ListParticipantsRequestValidator>();
        services.AddUseCases(typeof(ProvisionUser).Assembly);
        return services;
    }
}
