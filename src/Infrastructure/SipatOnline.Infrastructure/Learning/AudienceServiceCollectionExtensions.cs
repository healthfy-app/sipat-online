using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Audiences;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>
/// Who each training is for: the decisions live in the Application (<see cref="SaveTrainingAudience"/>,
/// <see cref="AudienceCheck"/>), and here only what reads and writes the groups and the reach of whoever asks.
/// </summary>
public static class AudienceServiceCollectionExtensions
{
    public static IServiceCollection AddTrainingAudiences(this IServiceCollection services)
    {
        services.AddScoped<TrainingReach>();
        services.AddScoped<ITrainingAudiences, EfTrainingAudiences>();
        services.AddScoped<IReachedTrainings, ReachedTrainings>();
        services.AddScoped<AudienceTraining>();
        services.AddScoped<AudienceCheck>();
        services.AddScoped<AudienceAudit>();
        services.AddScoped<GetTrainingAudience>();
        services.AddScoped<SaveTrainingAudience>();
        services.AddScoped<CountTrainingAudience>();
        return services;
    }
}
