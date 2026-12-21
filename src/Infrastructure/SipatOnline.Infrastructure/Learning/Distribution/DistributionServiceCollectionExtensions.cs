using Microsoft.Extensions.DependencyInjection;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>The pieces that deliver a company's trainings to its people, one per job.</summary>
public static class DistributionServiceCollectionExtensions
{
    public static IServiceCollection AddLearningDistribution(this IServiceCollection services)
    {
        services.AddScoped<CompanyLearningAccess>();
        services.AddScoped<CourseSnapshots>();
        services.AddScoped<DistributionAudit>();
        services.AddScoped<DistributionPeople>();
        services.AddScoped<TrackCreation>();
        services.AddScoped<CourseDistribution>();
        services.AddScoped<ProgramApplying>();
        services.AddScoped<DayPreparation>();
        services.AddScoped<DayDelivery>();
        services.AddScoped<MissingDays>();
        services.AddScoped<SipatOnline.Learning.Application.Participation.ILateDays>(provider => provider.GetRequiredService<MissingDays>());
        services.AddScoped<AssignmentDelivery>();
        services.AddScoped<DayTrackRefresh>();
        services.AddScoped<BonusLessonMerge>();
        services.AddScoped<DayMerge>();
        return services;
    }
}
