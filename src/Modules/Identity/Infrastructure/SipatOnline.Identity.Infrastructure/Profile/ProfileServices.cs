using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Identity.Infrastructure.Adapters;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Identity.Infrastructure.Queries;

namespace SipatOnline.Identity.Infrastructure.Profile;

/// <summary>What a person's page shows and changes, whoever opens it, and the copy of their own data.</summary>
internal static class ProfileServices
{
    public static IServiceCollection AddProfiles(this IServiceCollection services)
    {
        services.AddScoped<IParticipantRecordStore, EfParticipantRecordStore>();
        services.AddScoped<IParticipantProfileQueries, EfParticipantProfileQueries>();
        services.AddScoped<IPlacementSync, LearningPlacementSync>();
        services.AddScoped<ParticipantPlacement>();
        services.AddScoped<IProfileQueries, EfProfileQueries>();
        services.AddScoped<IProfileStore, EfProfileStore>();
        services.AddScoped<IChangePace, SharedChangePace>();
        services.AddScoped<IPersonalDataQueries, EfPersonalDataQueries>();
        services.AddScoped<IPersonalDataDocument, PersonalDataPdf>();
        services.AddScoped<PersonalDataExport>();
        return services;
    }
}
