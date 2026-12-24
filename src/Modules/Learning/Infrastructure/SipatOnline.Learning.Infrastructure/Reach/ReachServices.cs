using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Reach;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Learning.Infrastructure.Reach;

/// <summary>Which people and which trainings of the company whoever asks reaches.</summary>
internal static class ReachServices
{
    public static IServiceCollection AddCompanyReach(this IServiceCollection services)
    {
        services.AddScoped<TrainingReach>();
        services.AddScoped<ITrainingReach>(provider => provider.GetRequiredService<TrainingReach>());
        services.AddScoped<IReachedTrainings, ReachedTrainings>();
        services.AddScoped<IReachedPeople, ReachedPeople>();
        services.AddScoped<CompanyLearningAccess>();
        return services;
    }
}
