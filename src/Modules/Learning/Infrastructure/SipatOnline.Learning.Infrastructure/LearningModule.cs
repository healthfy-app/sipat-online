using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application.Tracks;

namespace SipatOnline.Learning.Infrastructure;

/// <summary>The use cases of the Learning module and what they share. The host adds it with one call.</summary>
public static class LearningModule
{
    public static IServiceCollection AddLearningModule(this IServiceCollection services)
    {
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<LearningProgressOptions>>().Value);
        services.AddScoped<LearningActor>();
        services.AddScoped<LearningChanges>();
        services.AddScoped<AssignedLessons>();
        services.AddScoped<ProgressSaving>();
        services.AddUseCases(typeof(CreateTrack).Assembly);
        return services;
    }
}
