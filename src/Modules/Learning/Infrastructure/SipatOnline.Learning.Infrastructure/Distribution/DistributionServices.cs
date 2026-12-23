using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Application.Participation;

namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>
/// What delivers a company's trainings to its people, one per job: the decisions live in the Application
/// (<see cref="DistributeCourse"/>, <see cref="ApplyProgram"/>, <see cref="DayDelivery"/>, <see cref="TrackCreation"/>),
/// and here only what reads and writes the rows.
/// </summary>
internal static class DistributionServices
{
    public static IServiceCollection AddDayDistribution(this IServiceCollection services)
    {
        services.AddScoped<CompanyLearningAccess>();
        services.AddScoped<CourseSnapshots>();
        services.AddScoped<DistributionAudit>();
        services.AddScoped<TrackCreation>();
        services.AddScoped<DayPreparation>();
        services.AddScoped<DayDelivery>();

        services.AddScoped<ICompanyLearningReads, EfCompanyLearningReads>();
        services.AddScoped<DistributionPeople>();
        services.AddScoped<IDistributionPeople>(provider => provider.GetRequiredService<DistributionPeople>());
        services.AddScoped<IDistributedTracks, EfDistributedTracks>();
        services.AddScoped<ITrackExtras, EfTrackExtras>();
        services.AddScoped<IDayContentReads, EfDayContentReads>();
        services.AddScoped<IDayTracks, EfDayTracks>();
        services.AddScoped<MissingDays>();
        services.AddScoped<ILateDays>(provider => provider.GetRequiredService<MissingDays>());
        services.AddScoped<IMissingDays>(provider => provider.GetRequiredService<MissingDays>());
        services.AddScoped<IAssignedDays, EfAssignedDays>();
        services.AddScoped<AssignmentDelivery>();
        services.AddScoped<IDayAssignments>(provider => provider.GetRequiredService<AssignmentDelivery>());
        services.AddScoped<DayTrackRefresh>();
        services.AddScoped<BonusLessonMerge>();
        services.AddScoped<DayMerge>();
        return services;
    }
}
