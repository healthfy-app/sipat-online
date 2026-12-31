using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Audiences;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Learning.Infrastructure.Audiences;

/// <summary>
/// Who each training is for: the decisions live in the Application (<see cref="AudienceSaving"/>,
/// <see cref="AudienceCheck"/>), and here only what reads and writes the groups.
/// </summary>
internal static class AudienceServices
{
    public static IServiceCollection AddTrainingAudiences(this IServiceCollection services)
    {
        services.AddScoped<ITrainingAudiences, EfTrainingAudiences>();
        services.AddScoped<AudienceTraining>();
        services.AddScoped<AudienceCheck>();
        services.AddScoped<AudienceFinding>();
        services.AddScoped<AudienceSaving>();
        // who a training being created is for, told to the Sipats module
        services.AddScoped<ITrainingGroups, TrainingGroups>();
        return services;
    }
}
