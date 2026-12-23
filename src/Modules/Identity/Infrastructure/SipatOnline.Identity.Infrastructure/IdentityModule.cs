using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Credentials;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Identity.Application.Signup.Roster;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Infrastructure.Adapters;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Identity.Infrastructure.Platform;
using SipatOnline.Identity.Infrastructure.Profile;
using SipatOnline.Identity.Infrastructure.Queries;
using SipatOnline.Identity.Infrastructure.Security;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;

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
        services.AddScoped<IPasswordRecoveryStore, EfPasswordRecoveryStore>();
        services.AddScoped<ICompanyAccountStore, EfCompanyAccountStore>();
        services.AddScoped<ICoordinationStore, EfCoordinationStore>();
        services.AddScoped<ICompanyTeamQueries, EfCompanyTeamQueries>();
        services.AddScoped<IParticipantArrival, LearningParticipantArrival>();
        services.AddScoped<ISessionQueries, EfSessionQueries>();
        services.AddScoped<ILoginThrottle, LoginAttemptLimiter>();
        services.AddOptions<LoginRateLimitOptions>().BindConfiguration(LoginRateLimitOptions.SectionName);
        services.AddScoped<ILoginAttemptCounter, EfLoginAttemptCounter>();
        services.AddScoped<ClosedTerm>();
        services.AddScoped<IPendingSignups, PendingSignups>();
        services.AddScoped<ISignupLinks, EfSignupLinks>();
        services.AddScoped<ISignupLinkStore, EfSignupLinkStore>();
        services.AddScoped<ISignupDeskQueries, EfSignupDeskQueries>();
        services.AddScoped<ISignupPlaceChecks, EfSignupPlaceChecks>();
        services.AddScoped<ISignupKeySeal, DataProtectionSignupKeySeal>();
        services.AddScoped<ISignupQueueQueries, EfSignupQueueQueries>();
        services.AddScoped<ISignupDecisionStore, EfSignupDecisionStore>();
        services.AddScoped<ISignupCorrectionStore, EfSignupCorrectionStore>();
        services.AddScoped<ISignupSeats, EfSignupSeats>();
        services.AddScoped<ISignupAdmissions, LearningSignupAdmissions>();
        services.AddScoped<ISignupRosterStore, EfSignupRosterStore>();
        services.AddScoped<IRegistryQueries, EfRegistryQueries>();
        services.AddScoped<IRegistryStore, EfRegistryStore>();
        services.AddScoped<IUnitSectorStore, EfUnitSectorStore>();
        services.AddScoped<IProfileRulesStore, EfProfileRulesStore>();
        services.AddScoped<IPlatformCompanyQueries, EfPlatformCompanyQueries>();
        services.AddScoped<IUnitPlaceStore, EfUnitPlaceStore>();
        services.AddScoped<IPlatformUserQueries, EfPlatformUserQueries>();
        services.AddScoped<IPlatformOperatorStore, EfPlatformOperatorStore>();
        services.AddScoped<IPlatformEmployeeQueries, EfPlatformEmployeeQueries>();
        services.AddScoped<IAccountAccessStore, EfAccountAccessStore>();
        services.AddScoped<EmployeeLessonProgress>();
        services.AddScoped<EfInitialClientAdminProvisioner>();
        services.AddScoped<SipatOnline.Tenancy.Application.Provisioning.IInitialClientAdminProvisioner>(provider =>
            provider.GetRequiredService<EfInitialClientAdminProvisioner>());
        services.AddScoped<SipatOnline.Tenancy.Application.Partners.IPartnerManagerProvisioner>(provider =>
            provider.GetRequiredService<EfInitialClientAdminProvisioner>());
        services.AddScoped<SipatOnline.Tenancy.Application.Payments.IOperatorPassword, IdentityOperatorPassword>();
        services.AddScoped<UnitCoordination>();
        services.AddScoped<ISignupDirectory, EfSignupDirectory>();
        services.AddScoped<ISignupRequestQueries, EfSignupRequestQueries>();
        services.AddScoped<ISignupEntryStore, EfSignupEntryStore>();
        services.AddScoped<ISignupArrival, LearningSignupArrival>();
        services.AddOptions<SignupOptions>().BindConfiguration(SignupOptions.SectionName)
            .Validate(options => options.PendingKept > TimeSpan.Zero && options.RefusedKept > TimeSpan.Zero,
                $"{SignupOptions.SectionName}: {nameof(SignupOptions.PendingKept)} and {nameof(SignupOptions.RefusedKept)} must be greater than zero.")
            .ValidateOnStart();
        services.AddScoped<IRetention, SignupRetention>();
        services.AddScoped<IVideoStorageOrigin, LearningVideoStorageOrigin>();
        services.AddScoped<ICompanyReach, EfCompanyReach>();
        // the session says which company it is of, and whether there are units (TenantClaimsPrincipalFactory)
        services.AddScoped<IUserClaimsPrincipalFactory<PlatformIdentityUser>, TenantClaimsPrincipalFactory>();
        services.AddScoped<IParticipantRecordStore, EfParticipantRecordStore>();
        services.AddScoped<IParticipantProfileQueries, EfParticipantProfileQueries>();
        services.AddScoped<IPlacementSync, LearningPlacementSync>();
        services.AddScoped<IProfileQueries, EfProfileQueries>();
        services.AddScoped<IProfileStore, EfProfileStore>();
        services.AddScoped<IPersonalDataQueries, EfPersonalDataQueries>();
        services.AddScoped<IPersonalDataDocument, PersonalDataPdf>();
        services.AddScoped<IParticipantImportStore, EfParticipantImportStore>();
        services.AddScoped<IPasswordRules, IdentityPasswordRules>();
        services.AddScoped<IChangePace, ChatPulseChangePace>();
        services.AddScoped<UserAccess>();
        services.AddScoped<UserJournal>();
        services.AddScoped<ManagedUsers>();
        services.AddScoped<AccountAccess>();
        services.AddScoped<CompanyPeopleAccess>();
        services.AddScoped<PersonalDataExport>();
        services.AddScoped<ImportLineUpdate>();
        services.AddScoped<ImportLineCreation>();
        services.AddScoped<ImportLineJudge>();
        services.AddScoped<ImportPlanner>();
        services.AddScoped<ImportWriter>();
        services.AddScoped<SignupLinkFinder>();
        services.AddScoped<SignupRefusalCounter>();
        services.AddScoped<SignupFormReader>();
        services.AddScoped<SignupPersonCheck>();
        services.AddScoped<SignupScreening>();
        services.AddScoped<SignupReceipts>();
        services.AddScoped<SignupEntryWriter>();
        services.AddScoped<SignupEnrollment>();
        services.AddScoped<SignupLinkEditor>();
        services.AddScoped<SignupLinkKeys>();
        services.AddScoped<SignupLinkViews>();
        services.AddScoped<SignupLinkHistory>();
        services.AddScoped<SignupLinkAccess>();
        services.AddScoped<SignupLinkSaver>();
        services.AddScoped<SignupFreeLogins>();
        services.AddScoped<SignupAlerts>();
        services.AddScoped<SignupDeskHistory>();
        services.AddScoped<SignupApproval>();
        services.AddScoped<RegistryAccess>();
        services.AddScoped<RegistryHistory>();
        services.AddScoped<PlatformOperatorCheck>();
        services.AddScoped<IValidator<ProvisionUserRequest>, ProvisionUserRequestValidator>();
        services.AddScoped<IValidator<ListUsersRequest>, ListUsersRequestValidator>();
        services.AddScoped<IValidator<ListParticipantsRequest>, ListParticipantsRequestValidator>();
        services.AddUseCases(typeof(ProvisionUser).Assembly);
        return services;
    }
}
