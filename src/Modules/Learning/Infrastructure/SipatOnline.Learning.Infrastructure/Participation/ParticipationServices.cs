using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Application.Covers;
using SipatOnline.Learning.Application.Lessons;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Contracts;
using SipatOnline.Learning.Infrastructure.Activities;
using SipatOnline.Learning.Infrastructure.Covers;
using SipatOnline.Learning.Infrastructure.Lessons;

namespace SipatOnline.Learning.Infrastructure.Participation;

/// <summary>The participant's side: the days they were given, with their videos, games and covers, and what they do of them.</summary>
internal static class ParticipationServices
{
    public static IServiceCollection AddParticipation(this IServiceCollection services)
    {
        services.AddOptions<LearningProgressOptions>().BindConfiguration(LearningProgressOptions.SectionName)
            .Validate(options => options.CompletionThresholdPercent is >= 1 and <= 100, "Learning completion threshold must be between 1 and 100.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<LearningProgressOptions>>().Value);

        services.AddScoped<DayReading>();
        services.AddScoped<IDeliveredDays, EfDeliveredDays>();
        services.AddScoped<ILessonProgressStore, EfLessonProgressStore>();
        services.AddScoped<AssignedTracks>();
        services.AddScoped<AssignedLessons>();
        services.AddScoped<ProgressSaving>();
        services.AddScoped<ILessonMediaStore, EfLessonMediaStore>();
        services.AddScoped<LessonAccess>();
        services.AddScoped<ITrainingCovers, EfTrainingCovers>();
        services.AddScoped<IDeliveredGames, EfDeliveredGames>();
        services.AddScoped<IActivityStore, EfActivityStore>();
        services.AddScoped<ParticipantActivities>();
        // how far people went, told to the other modules
        services.AddScoped<IPeopleProgress, PeopleProgress>();
        return services;
    }
}
