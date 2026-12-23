using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Infrastructure.Adapters;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Identity.Infrastructure.Platform;
using SipatOnline.Identity.Infrastructure.Profile;
using SipatOnline.Identity.Infrastructure.Queries;
using SipatOnline.Identity.Infrastructure.Security;
using SipatOnline.Identity.Infrastructure.Seeds;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.Identity.Infrastructure;

/// <summary>The people's accounts: the use cases, the stores behind them and what they ask of the other modules.</summary>
public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services)
    {
        services.AddFirstAccounts();
        services.AddSignIn();
        services.AddAccounts();
        services.AddRegistry();
        services.AddProfiles();
        services.AddPlatformDirectory();
        services.AddSignup();
        services.AddUseCases(typeof(ProvisionUser).Assembly);
        return services;
    }

    /// <summary>The people of a company, what each one takes care of and who may change it.</summary>
    private static void AddAccounts(this IServiceCollection services)
    {
        services.AddScoped<IUserAccountStore, EfUserAccountStore>();
        services.AddScoped<ICompanyPeopleStore, EfCompanyPeopleStore>();
        services.AddScoped<ICompanyAccountStore, EfCompanyAccountStore>();
        services.AddScoped<IAccountAccessStore, EfAccountAccessStore>();
        services.AddScoped<ICoordinationStore, EfCoordinationStore>();
        services.AddScoped<ICompanyTeamQueries, EfCompanyTeamQueries>();
        services.AddScoped<ICompanyReach, EfCompanyReach>();
        services.AddScoped<IParticipantArrival, LearningParticipantArrival>();
        services.AddScoped<UnitCoordination>();
        services.AddScoped<UserAccess>();
        services.AddScoped<UserJournal>();
        services.AddScoped<ManagedUsers>();
        services.AddScoped<AccountAccess>();
        services.AddScoped<CompanyPeopleAccess>();
        services.AddScoped<IValidator<ProvisionUserRequest>, ProvisionUserRequestValidator>();
        services.AddScoped<IValidator<ListUsersRequest>, ListUsersRequestValidator>();
        services.AddScoped<IValidator<ListParticipantsRequest>, ListParticipantsRequestValidator>();
        // the first account of a company or of a partner, and the password of who is signed in: the Tenancy module asks for them
        services.AddScoped<EfInitialClientAdminProvisioner>();
        services.AddScoped<IInitialClientAdminProvisioner>(provider => provider.GetRequiredService<EfInitialClientAdminProvisioner>());
        services.AddScoped<IPartnerManagerProvisioner>(provider => provider.GetRequiredService<EfInitialClientAdminProvisioner>());
        services.AddScoped<IOperatorPassword, IdentityOperatorPassword>();
    }

    /// <summary>The units and sectors of a company, what its people must fill in, and the sheet that brings them all at once.</summary>
    private static void AddRegistry(this IServiceCollection services)
    {
        services.AddScoped<IRegistryQueries, EfRegistryQueries>();
        services.AddScoped<IRegistryStore, EfRegistryStore>();
        services.AddScoped<IUnitSectorStore, EfUnitSectorStore>();
        services.AddScoped<IProfileRulesStore, EfProfileRulesStore>();
        services.AddScoped<RegistryAccess>();
        services.AddScoped<RegistryHistory>();
        services.AddScoped<IParticipantImportStore, EfParticipantImportStore>();
        services.AddScoped<ImportLineUpdate>();
        services.AddScoped<ImportLineCreation>();
        services.AddScoped<ImportLineJudge>();
        services.AddScoped<ImportPlanner>();
        services.AddScoped<ImportWriter>();
    }
}
